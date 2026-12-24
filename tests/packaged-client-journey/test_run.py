import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tarfile
import tempfile
import unittest
from unittest.mock import Mock, patch
import xml.etree.ElementTree as ET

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

    def test_prebuilt_gateway_requires_both_flags_in_the_launcher(self):
        environment = {"EventStore__CommandStatus__TtlSeconds": "90000",
                       "EventStore__Idempotency__TerminalRetentionSeconds": "90000"}
        verify_gateway_retention(platform_gateway(environment, PLATFORM_LAUNCHER), require_prebuilt=True)
        for flag in ("--no-build", "--no-restore"):
            launcher = [arg for arg in PLATFORM_LAUNCHER if arg != flag]
            with self.subTest(flag=flag), self.assertRaisesRegex(RuntimeError, "must launch with --no-build and --no-restore"):
                verify_gateway_retention(platform_gateway(environment, launcher + ["--", flag]), require_prebuilt=True)
        with self.assertRaisesRegex(RuntimeError, "must report its Platform dotnet launcher"):
            verify_gateway_retention(project_gateway(environment), require_prebuilt=True)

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
    def test_full_run_rejects_ineffective_gateway_settings_before_starting_outage_fixture(self):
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
                    "--apphost", str(apphost), "--fault-api-dll", str(api), "--require-prebuilt"]
            status = "EventStore__CommandStatus__TtlSeconds"
            terminal = "EventStore__Idempotency__TerminalRetentionSeconds"
            environment = {status: "90000", terminal: "90000"}
            cases = (
                (platform_gateway(environment, PLATFORM_LAUNCHER + ["--", "--EventStore:CommandStatus:TtlSeconds=89999"]),
                 "retain command status"),
                (platform_gateway({status: "90000"}, PLATFORM_LAUNCHER), "retain terminal idempotency"),
                (platform_gateway(environment, [arg for arg in PLATFORM_LAUNCHER if arg != "--no-build"]),
                 "must launch with --no-build and --no-restore"),
            )
            for gateway, error in cases:
                with (self.subTest(error=error), patch.object(sys, "argv", args),
                      patch("run.subprocess.run", side_effect=dotnet) as build,
                      patch("run.describe_resource", return_value=gateway) as describe,
                      patch("run.interrupted_status") as outage):
                    with self.assertRaisesRegex(RuntimeError, error):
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
            (["--build-only", "--require-prebuilt"], "--require-prebuilt is only used for full qualification"),
            (["--build-only", "--apphost", "app"], "only used for full qualification"),
            (["--without-status-outage", "--fault-api-dll", "api"], "only used for full qualification"),
            (["--build-only", "--without-status-outage"], "not allowed with argument"),
        )
        for options, expected in cases:
            with self.subTest(options=options):
                result = subprocess.run(base + options, capture_output=True, text=True, timeout=10)
                self.assertEqual(result.returncode, 2)
                self.assertIn(expected, result.stderr)

    def test_apphost_template_matches_platform_directives(self):
        repo_root = Path(__file__).resolve().parents[2]
        template_text = Path(__file__).with_name("platform-apphost.cs.template").read_text(encoding="utf-8")
        platform_text = (repo_root / "references/Hexalith.Platform/apphost.cs").read_text(encoding="utf-8")
        builds_props = ET.fromstring(
            (repo_root / "references/Hexalith.Builds/Props/Directory.Packages.props").read_text(encoding="utf-8"),
        )
        properties = {
            element.tag: (element.text or "").strip()
            for group in builds_props.findall("./PropertyGroup")
            for element in group
            if element.text
        }
        catalog_packages = {}
        for item in builds_props.findall("./ItemGroup/PackageVersion"):
            include = item.attrib.get("Include", "")
            version = item.attrib.get("Version", "")
            if version.startswith("$(") and version.endswith(")"):
                version = properties.get(version[2:-1], version)
            if include and version:
                catalog_packages[include] = version

        catalog_overrides = {
            "#:sdk Aspire.AppHost.Sdk": properties["HexalithAspireAppHostSdkVersion"],
            **{
                f"#:package {name}": catalog_packages[name]
                for name in (
                    "Aspire.Hosting.Docker",
                    "Aspire.Hosting.Kubernetes",
                    "Aspire.Hosting.Redis",
                    "Aspire.Hosting.Keycloak",
                    "CommunityToolkit.Aspire.Hosting.Dapr",
                    "System.Text.Json",
                )
            },
        }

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
        cryptography_directive = f"#:package Microsoft.Bcl.Cryptography@{catalog_packages['Microsoft.Bcl.Cryptography']}"
        self.assertEqual(1, template_directives.count(cryptography_directive))
        self.assertEqual(1, platform_directives.count(cryptography_directive))
        self.assertEqual(len(platform_directives), len(template_directives))
        for platform_directive, template_directive in zip(platform_directives, template_directives, strict=True):
            platform_head = platform_directive.split("@", 1)[0]
            template_head = template_directive.split("@", 1)[0]
            self.assertEqual(platform_head, template_head)
            if template_head in catalog_overrides:
                self.assertEqual(f"{template_head}@{catalog_overrides[template_head]}", template_directive)
            else:
                self.assertEqual(platform_directive, template_directive)
        self.assertIn("#:package System.Security.Cryptography.Pkcs@11.0.0", template_directives)

    def test_apphost_template_builds_in_release_with_nuget_audit(self):
        repo_root = Path(__file__).resolve().parents[2]
        with tempfile.TemporaryDirectory(prefix="apphost-template-audit-") as temp:
            work = Path(temp)
            platform = work / "Platform checkout"
            for name, destination in (("Hexalith.Platform", platform), ("Hexalith.Builds", work / "Hexalith.Builds")):
                # Exercise the checked-in imports and SDK/feed policy without reusing live build outputs.
                pin = subprocess.check_output(
                    ["git", "rev-parse", f"HEAD:references/{name}"], cwd=repo_root, text=True, timeout=15,
                ).strip()
                archive = work / f"{name}.tar"
                subprocess.run(
                    ["git", "archive", "--format=tar", "-o", str(archive), pin],
                    cwd=repo_root / "references" / name, check=True, timeout=60,
                )
                with tarfile.open(archive) as snapshot:
                    snapshot.extractall(destination, filter="data")
                archive.unlink()

            shutil.copyfile(Path(__file__).with_name("platform-apphost.cs.template"), platform / "apphost.cs")
            scratch = work / "scratch"
            scratch.mkdir()
            artifacts = work / "artifacts"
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
                    "hexalith_source_mapping_path",
                    "configuration",
                }
            }
            isolated_env.update(XDG_DATA_HOME=str(scratch), TMPDIR=str(scratch), TMP=str(scratch), TEMP=str(scratch))
            build = [
                "dotnet", "build", "apphost.cs", "-c", "Release", "--artifacts-path", str(artifacts),
                "-p:NuGetAudit=true", "-p:NuGetAuditMode=all", "-p:TreatWarningsAsErrors=true",
            ]
            if isolated_env.get("CI", "").lower() == "true":
                tool_root = os.environ.get("HexalithBuildsPublishedToolRoot")
                if tool_root is None:
                    # Managed CI already restored and verified this exact tool from the repository manifest.
                    tool_id = "hexalith.builds.module.cli"
                    manifest = json.loads((repo_root / ".config/dotnet-tools.json").read_text(encoding="utf-8"))
                    version = manifest["tools"][tool_id]["version"]
                    package_cache = subprocess.check_output(
                        ["dotnet", "nuget", "locals", "global-packages", "--list", "--force-english-output"],
                        cwd=repo_root, env=isolated_env, text=True, timeout=30,
                    ).strip()
                    prefix = "global-packages: "
                    self.assertTrue(package_cache.startswith(prefix), "Could not resolve the NuGet global package cache")
                    tool_root = str(Path(package_cache.removeprefix(prefix)) / tool_id / version / "tools/net11.0/any")
                self.assertTrue((Path(tool_root) / "Hexalith.Builds.Tooling.dll").is_file(),
                                "CI must restore the pinned published Builds Tooling assembly")
                isolated_env["HexalithBuildsPublishedToolRoot"] = tool_root
                # Platform's raw assembly reference does not flow to the file app as a project reference would.
                reference = work / "AppHostPublishedTooling.targets"
                reference.write_text(
                    "<Project>\n"
                    "  <ItemGroup Condition=\"'$(MSBuildProjectName)' == 'apphost.cs'\">\n"
                    "    <Reference Include=\"Hexalith.Builds.Tooling\"\n"
                    "               HintPath=\"$(HexalithBuildsPublishedToolRoot)/Hexalith.Builds.Tooling.dll\" />\n"
                    "  </ItemGroup>\n"
                    "</Project>\n",
                    encoding="utf-8",
                )
                build.append(f"-p:CustomAfterMicrosoftCommonTargets={reference}")
            result = subprocess.run(
                build,
                cwd=platform,
                env=isolated_env,
                capture_output=True,
                text=True,
                timeout=180,
                check=False,
            )
            combined = result.stdout + result.stderr
            self.assertEqual(0, result.returncode, combined)
            self.assertNotIn("NU1903", combined)
            assets = artifacts / "obj" / "apphost.cs" / "project.assets.json"
            libraries = json.loads(assets.read_text(encoding="utf-8"))["libraries"]
            self.assertIn("System.Security.Cryptography.Pkcs/11.0.0", libraries)
            self.assertIn("Microsoft.Bcl.Cryptography/11.0.1", libraries)
            self.assertIn("System.Text.Json/11.0.1", libraries)
