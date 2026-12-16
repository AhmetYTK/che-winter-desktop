"""Offline publisher utility. Keep signing keys outside the source directory."""

import argparse
import base64
import hashlib
import json
import os
import re
from pathlib import Path

from cryptography.hazmat.primitives import serialization
from cryptography.hazmat.primitives.asymmetric.ed25519 import Ed25519PrivateKey


def encode(data):
    return base64.b64encode(data).decode("ascii")


def main():
    cli = argparse.ArgumentParser()
    commands = cli.add_subparsers(dest="action", required=True)
    commands.add_parser("keygen")
    commands.add_parser("public")
    sign = commands.add_parser("sign")
    sign.add_argument("--version", required=True)
    sign.add_argument("--installer", type=Path, required=True)
    for command in commands.choices.values():
        command.add_argument("--key", type=Path, required=True)
    args = cli.parse_args()
    path = args.key.resolve()
    if Path(__file__).resolve().parent in path.parents:
        cli.error("Keep keys outside this project")
    if args.action == "keygen":
        key = Ed25519PrivateKey.generate()
        raw = key.private_bytes(
            serialization.Encoding.Raw,
            serialization.PrivateFormat.Raw,
            serialization.NoEncryption(),
        )
        with os.fdopen(
            os.open(
                path,
                os.O_WRONLY | os.O_CREAT | os.O_EXCL | getattr(os, "O_BINARY", 0),
                0o600,
            ),
            "wb",
        ) as f:
            f.write(raw)
    else:
        key = Ed25519PrivateKey.from_private_bytes(path.read_bytes())
    public = encode(
        key.public_key().public_bytes(
            serialization.Encoding.Raw, serialization.PublicFormat.Raw
        )
    )
    if args.action != "sign":
        print(public)
        return
    if public != os.environ.get("WINTER_PUBLIC_KEY"):
        cli.error("Signing key does not match WINTER_PUBLIC_KEY")
    if not re.fullmatch(
        r"(?:0|[1-9][0-9]{0,3})(?:\.(?:0|[1-9][0-9]{0,3})){2}", args.version
    ):
        cli.error("Use x.y.z version")
    if (
        args.installer.name != "che-Winter-Setup.exe"
        or not 0 < args.installer.stat().st_size <= 64 << 20
    ):
        cli.error("Unexpected installer name or size")
    data = args.installer.read_bytes()
    url = f"https://github.com/AhmetYTK/che-winter-releases/releases/download/v{args.version}/{args.installer.name}"
    payload = json.dumps(
        dict(
            version=args.version,
            url=url,
            sha256=hashlib.sha256(data).hexdigest(),
            size=len(data),
        ),
        separators=(",", ":"),
    ).encode()
    envelope = dict(payload=encode(payload), signature=encode(key.sign(payload)))
    args.installer.with_name("manifest.json").write_text(
        json.dumps(envelope, indent=2), encoding="utf-8"
    )


if __name__ == "__main__":
    main()
