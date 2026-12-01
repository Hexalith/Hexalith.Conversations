"""Build and run the installed client outside the source tree."""
import argparse
from contextlib import nullcontext
import json
import os
from pathlib import Path, PureWindowsPath
import shutil
import subprocess
import tempfile
from urllib.parse import urlsplit
import xml.etree.ElementTree as ET


from status_outage import describe_resource, interrupted_status


STATUS_TTL_KEY = "eventstore:commandstatus:ttlseconds"
TERMINAL_RETENTION_KEY = "eventstore:idempotency:terminalretentionseconds"


def public_origin(value):
    parts = urlsplit(value)
    if (parts.scheme in {"http", "https"} and parts.hostname and not parts.username and not parts.password
            and parts.path in {"", "/"} and not parts.query and not parts.fragment):
        return parts.scheme, parts.hostname, parts.port or (443 if parts.scheme == "https" else 80)
    return None


def configured_seconds(value):
    """Return a positive 32-bit decimal value, allowing leading zeroes."""
    value = str(value)
    if not value.isascii() or not value.isdecimal():
        return None
    digits = value.lstrip("0")
    if not digits or len(digits) > 10:
        return None
    seconds = int(digits)
    return seconds if seconds <= 2_147_483_647 else None


def gateway_application_args(gateway, *, require_prebuilt=False):
    # Aspire exposes the full launcher vector when Platform overrides the Project executable.
    properties = gateway.get("properties")
    args = properties.get("resource.appArgs") if isinstance(properties, dict) else None
    if not isinstance(args, list) or any(not isinstance(arg, str) for arg in args):
        raise RuntimeError("Cannot verify gateway retention without visible Aspire application arguments")

    resource_type = gateway.get("resourceType")
    executable = properties.get("executable.path")
    if (resource_type in {"Project", "Executable"} and isinstance(executable, str)
            and PureWindowsPath(executable).name.lower() in {"dotnet", "dotnet.exe"} and args[:1] == ["run"]):
        launcher = iter(args[1:])
        no_profile = False
        prebuilt_options = set()
        application = []
        for option in launcher:
            if option == "--":
                application = list(launcher)
                break
            if option == "--no-launch-profile":
                no_profile = True
            elif option in {"--project", "--configuration", "--artifacts-path"}:
                value = next(launcher, "")
                if not value or value.startswith("-"):
                    raise RuntimeError("Cannot verify gateway retention with an incomplete dotnet launcher option")
            elif option in {"--no-build", "--no-restore"}:
                prebuilt_options.add(option)
            elif option in {"-p:GeneratePackageOnBuild=false", "-p:UseAppHost=false"}:
                continue
            elif option.startswith("-p:PlatformEventStoreExtensionBindings=") and not any(c in option for c in ";,"):
                continue
            else:
                raise RuntimeError("Cannot verify gateway retention with an unsupported dotnet launcher option")
        if not no_profile:
            raise RuntimeError("Cannot verify gateway retention unless the dotnet launcher disables launch profiles")
        if require_prebuilt and prebuilt_options != {"--no-build", "--no-restore"}:
            raise RuntimeError("The prebuilt qualification gateway must launch with --no-build and --no-restore")
        return application

    if require_prebuilt:
        raise RuntimeError("The prebuilt qualification gateway must report its Platform dotnet launcher")
    if resource_type == "Project" and properties.get("project.launchCommand") in {"run", "direct"}:
        return args
    raise RuntimeError("Cannot verify gateway retention for the reported Aspire launch")


def verify_gateway_retention(gateway, *, require_prebuilt=False):
    retention_keys = {STATUS_TTL_KEY, TERMINAL_RETENTION_KEY}
    overrides = {}
    remaining = iter(gateway_application_args(gateway, require_prebuilt=require_prebuilt))
    for arg in remaining:
        # Match the gateway's .NET command-line provider with no switch mappings.
        option, separator, value = arg.partition("=")
        if option.startswith("--"):
            key = option[2:]
        elif option.startswith("/"):
            key = option[1:]
        elif option.startswith("-"):
            if separator:
                raise RuntimeError("Cannot verify gateway retention with an unmapped short command-line option")
            continue
        elif separator:
            key = option
        else:
            continue
        if not separator:
            value = next(remaining, None)
        key = key.lower()
        if value is not None and key in retention_keys:
            overrides[key] = value

    fallback = {}
    for name, value in gateway["environment"].items():
        key = name.replace("__", ":").lower()
        if key in retention_keys and key not in overrides:
            if key in fallback:
                raise RuntimeError("Cannot verify gateway retention with ambiguous environment settings")
            fallback[key] = value
    settings = fallback | overrides
    ttl = configured_seconds(settings.get(STATUS_TTL_KEY))
    if ttl is None or ttl < 90_000:
        raise RuntimeError("The qualification gateway must retain command status for at least 90000 seconds")
    # EventStore refuses to start when terminal idempotency retention, 86400 seconds by default, is below the status TTL.
    retention = configured_seconds(settings.get(TERMINAL_RETENTION_KEY))
    if retention is None or retention < ttl:
        raise RuntimeError("The qualification gateway must retain terminal idempotency records at least as long as command status")


def verify_host_configuration(apphost, inputs, *, require_prebuilt=False):
    verify_gateway_retention(describe_resource(apphost, "eventstore"), require_prebuilt=require_prebuilt)

    domain = describe_resource(apphost, "conversations")["environment"]
    sidecar = public_origin(inputs["CONVERSATIONS_DOMAIN_DAPR_ORIGIN"])
    if (sidecar is None or sidecar[0] != "http" or sidecar[1] not in {"localhost", "127.0.0.1", "::1"}
            or str(sidecar[2]) != str(domain.get("DAPR_HTTP_PORT"))):
        raise RuntimeError("CONVERSATIONS_DOMAIN_DAPR_ORIGIN must identify the selected domain sidecar")

    prefix = "conversations:pilot:humanpartybindings:"
    bindings = {}
    for key, value in domain.items():
        key = key.replace("__", ":").lower()
        if key.startswith(prefix):
            child, _, field = key[len(prefix):].partition(":")
            if field in {"tenantid", "principalid", "partyid"}:
                binding = bindings.setdefault(child, {})
                if field in binding:
                    raise RuntimeError("The Conversations host reports ambiguous Party binding settings")
                binding[field] = value
    matches = [entry for entry in bindings.values()
               if entry.get("tenantid") == inputs["CONVERSATIONS_OTHER_TENANT"]
               and entry.get("principalid") == inputs["CONVERSATIONS_OTHER_SUBJECT"]]
    if len(matches) != 1 or matches[0].get("partyid") != inputs["CONVERSATIONS_OTHER_PARTY"]:
        raise RuntimeError("The qualification reader must have one exact Party binding in the running Conversations domain")

    api = describe_resource(apphost, "conversations-api")
    origin = public_origin(inputs["CONVERSATIONS_ORIGIN"])
    if origin is None or not any(origin == public_origin(url["url"]) for url in api.get("urls", []) if not url.get("isInternal", False)):
        raise RuntimeError("CONVERSATIONS_ORIGIN must match a published endpoint of the selected pilot API")
    return api["environment"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--feed", type=Path, required=True)
    parser.add_argument("--version", required=True)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--build-only", action="store_true", help="Verify package installation and compilation")
    mode.add_argument("--without-status-outage", action="store_true", help="Run partial live checks without the status interruption")
    parser.add_argument("--fault-api-dll", type=Path, help="Run a second copy of the real API with interrupted command status confirmation")
    parser.add_argument("--apphost", type=Path, help="Running local Platform AppHost for the status-interruption fixture")
    parser.add_argument("--require-prebuilt", action="store_true", help="Verify the gateway launched without building or restoring")
    args = parser.parse_args()
    full = not (args.build_only or args.without_status_outage)
    if full and (args.apphost is None or args.fault_api_dll is None):
        parser.error("Full qualification requires --apphost and --fault-api-dll")
    if not full and (args.apphost is not None or args.fault_api_dll is not None):
        parser.error("--apphost and --fault-api-dll are only used for full qualification")
    if not full and args.require_prebuilt:
        parser.error("--require-prebuilt is only used for full qualification")
    owners = ["Hexalith.Conversations.Client", "Hexalith.Conversations.Contracts"]
    feed = args.feed.resolve(strict=True)
    for owner in owners:
        if not (feed / f"{owner}.{args.version}.nupkg").is_file():
            parser.error(f"Feed is missing {owner} {args.version}")

    with tempfile.TemporaryDirectory(prefix="conversations-adopter-") as tmp:
        work = Path(tmp)
        shutil.copyfile(Path(__file__).with_name("Program.cs"), work / "Program.cs")
        shutil.copyfile(Path(__file__).with_name("Journey.csproj.template"), work / "Journey.csproj")
        config = ET.Element("configuration")
        sources = ET.SubElement(config, "packageSources")
        ET.SubElement(sources, "clear")
        mapping = ET.SubElement(config, "packageSourceMapping")
        for key, source, patterns in (
            ("candidate", str(feed), owners),
            ("nuget.org", "https://api.nuget.org/v3/index.json", ["*"]),
        ):
            ET.SubElement(sources, "add", key=key, value=source)
            group = ET.SubElement(mapping, "packageSource", key=key)
            for pattern in patterns:
                ET.SubElement(group, "package", pattern=pattern)
        ET.ElementTree(config).write(work / "NuGet.Config", encoding="utf-8")
        env = dict(os.environ, NUGET_PACKAGES=str(work / "packages"))
        # The adopter must not inherit the producer's injected MSBuild project-reference mapping.
        for key in ("CustomBeforeDirectoryBuildProps", "CustomAfterMicrosoftCommonProps", "CustomBeforeDirectoryBuildTargets",
                    "CustomAfterDirectoryBuildTargets", "AfterMicrosoftNETSdkTargets", "HEXALITH_SOURCE_MAPPING_HASH", "Configuration"):
            env.pop(key, None)

        def run(*args):
            subprocess.run(["dotnet", *args], cwd=work, env=env, check=True)
        version = f"-p:ClientVersion={args.version}"
        run("restore", "Journey.csproj", "--configfile", "NuGet.Config", version)
        libraries = json.loads((work / "obj/project.assets.json").read_text())["libraries"]
        for owner in owners:
            if libraries.get(f"{owner}/{args.version}", {}).get("type") != "package":
                raise SystemExit(f"Unexpected resolved {owner} identity")
        run("build", "-c", "Release", "--no-restore", version)
        if args.build_only:
            print("Passed package installation and compilation.")
            return

        fixture = nullcontext()
        if full:
            apphost = args.apphost.resolve(strict=True)
            api_settings = verify_host_configuration(apphost, env, require_prebuilt=args.require_prebuilt)
            fixture = interrupted_status(api_settings, args.fault_api_dll.resolve(strict=True))
        env.pop("CONVERSATIONS_STATUS_FAILURE_ORIGIN", None)
        with fixture as origin:
            if origin is not None:
                env["CONVERSATIONS_STATUS_FAILURE_ORIGIN"] = origin
            run("bin/Release/net11.0/Journey.dll")
        if full:
            print("Passed full packaged-client qualification, including interrupted status confirmation.")
        else:
            print("Passed partial packaged-client journey without status interruption.")


if __name__ == "__main__":
    main()
