"""Build from the repository root. No publication or secret material required."""

import argparse
import base64
import hashlib
import os
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path

from scripts.patch_icon import patch_icon

DIST = Path("dist")
REFS = "mscorlib System System.Core System.Xml System.Xaml System.Windows.Forms System.Drawing WindowsBase PresentationCore PresentationFramework UIAutomationClient UIAutomationTypes"


def run(*args, **kwargs):
    subprocess.run(args, check=True, **kwargs)


def compile_overlay(out, mode):
    refs = Path(
        os.environ.get(
            "NET48_REFS",
            r"C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8",
        )
    )
    compiler = os.environ.get(
        "CSC", r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    )
    command = ["dotnet", compiler] if compiler.endswith(".dll") else [compiler]
    extra = []
    if mode == "FIXTURE":
        extra = ["-main:ComposerTest"]
    sources = sorted(Path("app").glob("*.cs"))
    if extra:
        sources.extend([Path("scripts/ComposerTest.cs"), Path("scripts/GiftTest.cs")])
    run(
        *command,
        "-nologo",
        "-langversion:5",
        "-nostdlib",
        "-noconfig",
        "-optimize+",
        "-target:exe" if extra else "-target:winexe",
        "-platform:" + ("x64" if mode == "STORE" else "anycpu"),
        "-codepage:65001",
        "-win32icon:" + str(Path("app/Winter.ico").resolve()),
        "-out:" + str(Path(out).resolve()),
        "-define:" + mode,
        *["-r:" + str(refs / (name + ".dll")) for name in REFS.split()],
        "-resource:"
        + str(Path("app/Settings.xaml").resolve())
        + ",Winter.Settings.xaml",
        *extra,
        *[str(path.resolve()) for path in sources],
    )


def package(exe):
    from PIL import Image

    keys = ["STORE_NAME", "STORE_PUBLISHER", "STORE_DISPLAY"]
    if not all(os.getenv(k, "").strip() for k in keys):
        raise SystemExit("Partner Center values required: " + ", ".join(keys))
    sdk = Path(os.environ["ProgramFiles(x86)"]) / "Windows Kits/10/bin"
    tool = max(
        sdk.glob("10.*/x64/makeappx.exe"),
        key=lambda p: tuple(map(int, p.parents[1].name.split("."))),
    )
    with tempfile.TemporaryDirectory() as temp:
        stage = Path(temp)
        shutil.copyfile(exe, stage / "Winter.exe")
        (stage / "Assets").mkdir()
        with Image.open("app/Winter.ico") as icon:
            for name, size in [("StoreLogo", 50), ("Tile", 150), ("App", 44)]:
                icon.resize((size, size), Image.Resampling.LANCZOS).save(
                    stage / "Assets" / (name + ".png")
                )
        for _, (prefix, uri) in ET.iterparse(
            "store/AppxManifest.xml", events=["start-ns"]
        ):
            ET.register_namespace(prefix, uri)
        xml = ET.parse("store/AppxManifest.xml")
        identity = xml.find("{*}Identity")
        identity.set("Name", os.environ["STORE_NAME"])
        identity.set("Publisher", os.environ["STORE_PUBLISHER"])
        xml.find(".//{*}PublisherDisplayName").text = os.environ["STORE_DISPLAY"]
        xml.write(stage / "AppxManifest.xml", encoding="utf-8", xml_declaration=True)
        out = DIST / "che-Winter.msix"
        run(tool, "pack", "/d", stage, "/p", out, "/o")
        checksum(out)


def checksum(out):
    digest = hashlib.sha256(out.read_bytes()).hexdigest()
    Path(str(out) + ".sha256").write_text(
        digest + "  " + out.name + "\n", encoding="ascii"
    )


def main():
    cli = argparse.ArgumentParser()
    cli.add_argument("channel", choices=["test", "direct", "store", "msix"])
    args = cli.parse_args()
    DIST.mkdir(exist_ok=True)
    if args.channel in ("store", "msix"):
        exe = DIST / "Winter.exe"
        compile_overlay(exe, "STORE")
        if "/check-update".encode("utf-16le") in exe.read_bytes():
            raise SystemExit("Unexpected updater in Store executable")
        checksum(exe)
        if args.channel == "msix":
            package(exe)
        return

    flags = "-s -w -H=windowsgui"
    if args.channel == "direct":
        key = os.environ.get("WINTER_PUBLIC_KEY", "")
        if len(base64.b64decode(key, validate=True)) != 32:
            raise SystemExit("WINTER_PUBLIC_KEY must be a base64 Ed25519 public key")
        flags += " -X main.publisherKey=" + key
    compile_overlay("app/overlay.exe", args.channel.upper())
    if args.channel == "test":
        preview = DIST / "che-Winter-0.11-Test.exe"
        shutil.copyfile("app/overlay.exe", preview)
        checksum(preview)
    env = dict(
        os.environ, GO111MODULE="off", GOOS="windows", GOARCH="386", CGO_ENABLED="0"
    )
    out = DIST / (
        "che-Winter-Setup.exe" if args.channel == "direct" else "Winter-Test-Setup.exe"
    )
    for directory, dest in [("app", Path("setup/app.exe")), ("setup", out)]:
        run(
            "go",
            "build",
            "-trimpath",
            "-buildvcs=false",
            "-ldflags=" + flags,
            "-o",
            dest.absolute(),
            ".",
            cwd=directory,
            env=env,
        )
        patch_icon(dest)
        flags = "-s -w -H=windowsgui"
    checksum(out)


if __name__ == "__main__":
    main()
