import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import Mock, patch

from run import main, verify_gateway_retention, verify_host_configuration
from status_outage import describe_resource


def project_gateway(environment, args=None):
    return {"resourceType": "Project", "environment": environment,
            "properties": {"project.launchCommand": "run", "resource.appArgs": args or []}}


def platform_gateway(environment, launcher):
    return {"resourceType": "Project", "environment": environment,
            "properties": {"executable.path": "dotnet", "resource.appArgs": launcher}}


PLATFORM_LAUNCHER = ["run", "--project", "/app/EventStore.csproj", "--configuration", "Debug",
                     "--no-launch-profile", "-p:GeneratePackageOnBuild=false", "--no-build", "--no-restore"]


class HostConfigurationTest(unittest.TestCase):
    def test_reader_binding_and_effective_gateway_retention(self):
        inputs = {
            "CONVERSATIONS_OTHER_TENANT": "second-tenant",
            "CONVERSATIONS_OTHER_SUBJECT": "reader",
            "CONVERSATIONS_OTHER_PARTY": "reader-party",
            "CONVERSATIONS_DOMAIN_DAPR_ORIGIN": "http://127.0.0.1:3505",
            "CONVERSATIONS_ORIGIN": "https://localhost:7480",
        }
        prefix = "Conversations__Pilot__HumanPartyBindings__"
        reader = {prefix + "0__TenantId": "second-tenant", prefix + "0__PrincipalId": "reader",
                  prefix + "0__PartyId": "reader-party"}
        duplicate = {key.replace("__0__", "__named__"): value for key, value in reader.items()}
        ttl, retention = "EventStore__CommandStatus__TtlSeconds", "EventStore__Idempotency__TerminalRetentionSeconds"
        gateway = {ttl: "90000", retention: "90000"}
        cases = (
            (gateway, reader, {}, None),
            ({ttl: "90001", retention: "90001"}, reader | {prefix + "1__TenantId": "first-tenant"}, {}, None),
            (gateway | {retention: "2147483647"}, reader, {}, None),
            (gateway | {ttl: "86400"}, reader, {}, "retain command status"),
            (gateway | {ttl: "invalid"}, reader, {}, "retain command status"),
            ({retention: "90000"}, reader, {}, "retain command status"),
            ({ttl: "90000"}, reader, {}, "terminal idempotency"),
            (gateway | {retention: "86400"}, reader, {}, "terminal idempotency"),
            (gateway | {ttl: "90001"}, reader, {}, "terminal idempotency"),
            ({ttl: "090000", retention: "00000090000"}, reader, {}, None),
            (gateway | {retention: "21474836470"}, reader, {}, "terminal idempotency"),
            (gateway | {retention: "2147483648"}, reader, {}, "terminal idempotency"),
            (gateway | {retention: "-90000"}, reader, {}, "terminal idempotency"),
            (gateway, {}, {}, "one exact Party binding"),
            (gateway, reader | {prefix + "0__PartyId": "wrong-party"}, {}, "one exact Party binding"),
            (gateway, reader | duplicate, {}, "one exact Party binding"),
            (gateway, reader, {"CONVERSATIONS_DOMAIN_DAPR_ORIGIN": "http://localhost:3506"}, "selected domain sidecar"),
            (gateway, reader, {"CONVERSATIONS_ORIGIN": "https://localhost:7481"}, "selected pilot API"),
        )
        for settings, domain, overrides, error in cases:
            with self.subTest(gateway=settings, error=error), patch("run.describe_resource", side_effect=[
                project_gateway(settings),
                {"environment": {"DAPR_HTTP_PORT": "3505"} | domain},
                {"environment": {"DAPR_HTTP_PORT": "3510"},
                 "urls": [{"url": "https://localhost:7480/"}, {"url": "https://localhost:7481/", "isInternal": True}]},
            ]):
                if error is None:
                    self.assertEqual(verify_host_configuration(Path("apphost.cs"), inputs | overrides),
                                     {"DAPR_HTTP_PORT": "3510"})
                else:
                    with self.assertRaisesRegex(RuntimeError, error):
                        verify_host_configuration(Path("apphost.cs"), inputs | overrides)

    def test_gateway_retention_matches_argument_precedence_and_supported_switch_forms(self):
        status = "EventStore:CommandStatus:TtlSeconds"
        terminal = "EventStore:Idempotency:TerminalRetentionSeconds"
        environment = {status.replace(":", "__"): "90000", terminal.replace(":", "__"): "90000"}
        cases = (
            ([f"--{status.upper()}=86400"], "retain command status"),
            ([f"/{terminal}", "86400"], "terminal idempotency"),
            ([f"/{status}=90001", f"--{terminal}", "90002"], None),
            ([f"{status}=89999", f"--{status.lower()}", "90000"], None),
            ([f"--{status}=90000", f"{status.lower()}=89999"], "retain command status"),
            ([f"--{terminal}=90001", f"--{status}=90002"], "terminal idempotency"),
            ([f"--{status}="], "retain command status"),
            ([f"--{status}"], None),
            (["--unrelated", f"--{status}=89999"], None),
            ([f"-{status}=89999"], "unmapped short"),
        )
        for index, (args, error) in enumerate(cases):
            resource = project_gateway(environment, args)
            with self.subTest(case=index):
                if error is None:
                    verify_gateway_retention(resource)
                else:
                    with self.assertRaisesRegex(RuntimeError, error):
                        verify_gateway_retention(resource)

    def test_gateway_retention_separates_platform_launcher_from_application_arguments(self):
        environment = {"EventStore__CommandStatus__TtlSeconds": "90000",
                       "EventStore__Idempotency__TerminalRetentionSeconds": "90000"}
        status = "--EventStore:CommandStatus:TtlSeconds"
        terminal = "--EventStore:Idempotency:TerminalRetentionSeconds"
        cases = (
            (PLATFORM_LAUNCHER, None),
            (PLATFORM_LAUNCHER + ["--", status, "89999"], "retain command status"),
            (PLATFORM_LAUNCHER + ["--", f"{terminal}=89999"], "terminal idempotency"),
            (PLATFORM_LAUNCHER + ["--artifacts-path", "/app/build", "-p:UseAppHost=false",
                                  "-p:PlatformEventStoreExtensionBindings=/app/bindings.props", "--",
                                  f"{status}=90001", f"{terminal}=90001"], None),
            (PLATFORM_LAUNCHER + [f"{status}=89999"], "unsupported dotnet launcher"),
            (PLATFORM_LAUNCHER + ["--environment", "EventStore__CommandStatus__TtlSeconds=89999"],
             "unsupported dotnet launcher"),
            (PLATFORM_LAUNCHER + ["-p:RunArguments=unsafe"], "unsupported dotnet launcher"),
            (PLATFORM_LAUNCHER + ["--project", "--", f"{status}=89999"], "incomplete dotnet launcher"),
            ([arg for arg in PLATFORM_LAUNCHER if arg != "--no-launch-profile"], "disables launch profiles"),
            (["exec", "EventStore.dll"], "reported Aspire launch"),
        )
        for index, (launcher, error) in enumerate(cases):
            with self.subTest(case=index):
                resource = platform_gateway(environment, launcher)
                if error is None:
                    verify_gateway_retention(resource)
                else:
                    with self.assertRaisesRegex(RuntimeError, error):
                        verify_gateway_retention(resource)

    def test_gateway_retention_refuses_unavailable_application_arguments(self):
        for properties in (None, {}, {"resource.appArgs": None}, {"resource.appArgs": [None]},
                           {"resource.appArgs": "[]"}):
            with self.subTest(properties=properties), self.assertRaisesRegex(RuntimeError, "visible Aspire"):
                verify_gateway_retention({"environment": {}, "properties": properties})

    def test_gateway_retention_normalizes_environment_keys_and_refuses_ambiguous_aliases(self):
        environment = {"eventstore__commandstatus__ttlseconds": "90000",
                       "EventStore:Idempotency:TerminalRetentionSeconds": "90000"}
        resource = project_gateway(environment)
        verify_gateway_retention(resource)
        environment["EventStore:CommandStatus:TtlSeconds"] = "89999"
        with self.assertRaisesRegex(RuntimeError, "ambiguous environment"):
            verify_gateway_retention(resource)

    def test_describe_requires_the_named_running_resource(self):
        running = {"name": "conversations", "state": "Running", "environment": {}}
        isolated = running | {"name": "conversations-dfxmmxfb", "displayName": "conversations"}
        unnamed = running | {"displayName": None}
        cases = ([running], [isolated], [unnamed], [], [running, running], [running | {"state": "Exited"}],
                 [running | {"name": "eventstore"}], [running | {"displayName": "eventstore"}])
        for resources in cases:
            with self.subTest(resources=resources), patch("status_outage.subprocess.run", return_value=Mock(
                stdout=json.dumps({"resources": resources}),
            )):
                if resources in ([running], [isolated], [unnamed]):
                    self.assertEqual(describe_resource(Path("apphost.cs"), "conversations"), resources[0])
                else:
                    with self.assertRaisesRegex(RuntimeError, "one running conversations"):
                        describe_resource(Path("apphost.cs"), "conversations")


class JourneyRunnerTest(unittest.TestCase):
    def test_full_run_rejects_command_line_ttl_override_before_starting_outage_fixture(self):
        version = "1.0.0"
        packages = ("Hexalith.Conversations.Client", "Hexalith.Conversations.Contracts")
        with tempfile.TemporaryDirectory() as temp:
            feed = Path(temp)
            for package in packages:
                (feed / f"{package}.{version}.nupkg").touch()
            apphost = feed / "apphost.cs"
            apphost.touch()
            api = feed / "Hexalith.Conversations.Api.dll"
            api.touch()

            def dotnet(command, *, cwd, **_):
                if command[1] == "restore":
                    assets = cwd / "obj" / "project.assets.json"
                    assets.parent.mkdir()
                    assets.write_text(json.dumps({"libraries": {
                        f"{package}/{version}": {"type": "package"} for package in packages
                    }}))

            args = ["run.py", "--feed", str(feed), "--version", version,
                    "--apphost", str(apphost), "--fault-api-dll", str(api)]
            gateway = platform_gateway({"EventStore__CommandStatus__TtlSeconds": "90000",
                                        "EventStore__Idempotency__TerminalRetentionSeconds": "90000"},
                                       PLATFORM_LAUNCHER + ["--", "--EventStore:CommandStatus:TtlSeconds=89999"])
            with (patch.object(sys, "argv", args), patch("run.subprocess.run", side_effect=dotnet) as build,
                  patch("run.describe_resource", return_value=gateway) as describe,
                  patch("run.interrupted_status") as outage):
                with self.assertRaisesRegex(RuntimeError, "retain command status"):
                    main()
                describe.assert_called_once_with(apphost.resolve(), "eventstore")
                outage.assert_not_called()
                self.assertEqual([call.args[0][1] for call in build.call_args_list], ["restore", "build"])

    def test_live_modes_require_their_matching_arguments(self):
        runner = str(Path(__file__).with_name("run.py"))
        base = [sys.executable, runner, "--feed", "unused", "--version", "1.0.0"]
        cases = (
            ([], "Full qualification requires"),
            (["--fault-api-dll", "api"], "Full qualification requires"),
            (["--apphost", "app"], "Full qualification requires"),
            (["--build-only", "--apphost", "app"], "only used for full qualification"),
            (["--without-status-outage", "--fault-api-dll", "api"], "only used for full qualification"),
            (["--build-only", "--without-status-outage"], "not allowed with argument"),
        )
        for options, expected in cases:
            with self.subTest(options=options):
                result = subprocess.run(base + options, capture_output=True, text=True, timeout=10)
                self.assertEqual(result.returncode, 2)
                self.assertIn(expected, result.stderr)

    def test_apphost_template_matches_platform_directives_and_gateway_retention(self):
        repo_root = Path(__file__).resolve().parents[2]
        template_text = Path(__file__).with_name("platform-apphost.cs.template").read_text(encoding="utf-8")
        platform_text = (repo_root / "references/Hexalith.Platform/apphost.cs").read_text(encoding="utf-8")

        def active_header_directives(source):
            lines = source.splitlines()
            first_using = next(
                (i for i, line in enumerate(lines) if line.lstrip().startswith("using ")),
                len(lines),
            )
            after_using = [line.strip() for line in lines[first_using:] if line.lstrip().startswith("#:")]
            self.assertEqual([], after_using, "file-based AppHost directives must precede using directives")
            return [
                line.strip()
                for line in lines[:first_using]
                if line.lstrip().startswith(("#:sdk ", "#:property ", "#:package "))
            ]

        template_directives = active_header_directives(template_text)
        platform_directives = active_header_directives(platform_text)
        self.assertEqual(platform_directives, template_directives)
        self.assertIn("#:package System.Security.Cryptography.Pkcs@11.0.0", template_directives)

        # Strip // and /* */ comments while preserving double-quoted string literals.
        token_pattern = re.compile(r'"(?:\\.|[^"\\])*"|//[^\n]*|/\*.*?\*/', re.DOTALL)
        uncommented = token_pattern.sub(lambda m: m.group(0) if m.group(0).startswith('"') else "", template_text)

        eventstore_match = re.search(r'if\s*\(\s*service\.Name\s*==\s*"eventstore"\s*\)\s*(?:\{[^}]*\}|[^;]*;)', uncommented, re.DOTALL)
        self.assertIsNotNone(eventstore_match, "missing if (service.Name == \"eventstore\") block")
        eventstore_block = eventstore_match.group(0)
        self.assertRegex(eventstore_block, r'\.WithEnvironment\(\s*"EventStore__CommandStatus__TtlSeconds"\s*,\s*"90000"\s*\)')
        self.assertRegex(eventstore_block, r'\.WithEnvironment\(\s*"EventStore__Idempotency__TerminalRetentionSeconds"\s*,\s*"90000"\s*\)')
        self.assertRegex(uncommented, r'UsePrebuiltProjects\s*=\s*builder\.Configuration\.GetValue<bool>\(\s*"Platform:UsePrebuiltProjects"\s*\)')

    def test_apphost_template_builds_in_release_with_nuget_audit(self):
        repo_root = Path(__file__).resolve().parents[2]
        template_text = Path(__file__).with_name("platform-apphost.cs.template").read_text(encoding="utf-8")
        composition_project = (
            repo_root / "references/Hexalith.Platform/src/Hexalith.Platform.Composition/Hexalith.Platform.Composition.csproj"
        ).resolve(strict=True)
        builds_root = (repo_root / "references/Hexalith.Builds").resolve(strict=True)
        relative_directive = "#:project src/Hexalith.Platform.Composition/Hexalith.Platform.Composition.csproj"
        self.assertIn(relative_directive, template_text)

        with tempfile.TemporaryDirectory(prefix="apphost-template-audit-") as temp:
            work = Path(temp)
            xdg_data = work / "xdg-data"
            xdg_data.mkdir()
            (work / "Directory.Build.props").write_text(
                "<Project><PropertyGroup>"
                "<TargetFramework>net11.0</TargetFramework>"
                "<Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings>"
                "<RestoreEnablePackagePruning>false</RestoreEnablePackagePruning>"
                "<WarningsNotAsErrors>$(WarningsNotAsErrors);CS0618;ASPIRE012</WarningsNotAsErrors>"
                "</PropertyGroup></Project>\n",
                encoding="utf-8",
            )
            (work / "Directory.Build.targets").write_text(
                f'<Project><ItemGroup><ProjectReference Update="{composition_project}">'
                "<IsAspireProjectResource>false</IsAspireProjectResource>"
                "<ReferenceOutputAssembly>true</ReferenceOutputAssembly>"
                "</ProjectReference></ItemGroup></Project>\n",
                encoding="utf-8",
            )
            apphost = work / "apphost.cs"
            apphost.write_text(
                template_text.replace(relative_directive, f"#:project {composition_project}", 1),
                encoding="utf-8",
            )
            isolated_env = {
                key: value
                for key, value in os.environ.items()
                if key.lower() not in {
                    "custombeforedirectorybuildprops",
                    "customaftermicrosoftcommonprops",
                    "custombeforedirectorybuildtargets",
                    "customafterdirectorybuildtargets",
                    "aftermicrosoftnetsdktargets",
                    "hexalith_source_mapping_hash",
                    "configuration",
                    "ci",
                }
            }
            isolated_env["XDG_DATA_HOME"] = str(xdg_data)
            result = subprocess.run(
                [
                    "dotnet",
                    "build",
                    str(apphost),
                    "-c",
                    "Release",
                    "-p:NuGetAudit=true",
                    "-p:NuGetAuditMode=all",
                    "-p:TreatWarningsAsErrors=true",
                    f"-p:HexalithBuildsRoot={builds_root}",
                ],
                cwd=work,
                env=isolated_env,
                capture_output=True,
                text=True,
                timeout=180,
                check=False,
            )
            combined = result.stdout + result.stderr
            self.assertEqual(0, result.returncode, combined)
            self.assertNotIn("NU1903", combined)
            assets_files = list(xdg_data.rglob("project.assets.json"))
            self.assertEqual(1, len(assets_files), f"expected one project.assets.json, found {assets_files}")
            libraries = json.loads(assets_files[0].read_text(encoding="utf-8"))["libraries"]
            self.assertIn("System.Security.Cryptography.Pkcs/11.0.0", libraries)
