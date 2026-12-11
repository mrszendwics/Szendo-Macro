# Security policy

## Reporting a vulnerability

Please do not publish a token, credential, private URL, personal data, or an exploit in a public issue. Open a private security report through the repository's GitHub Security tab, or contact the maintainer through the Szendo Tweaks Discord community.

Include the affected version, Windows/.NET version, reproduction steps, and a redacted log. Remove access tokens and machine identifiers before sending anything.

## Safe handling

- Never commit Discord bot tokens, OAuth client secrets, API tokens, passwords, or recovery codes.
- Revoke a token immediately if it was pasted into a public place.
- Download release binaries only from the repository's Releases page and verify their SHA-256 checksum.
- The source repository is the authoritative place to review behaviour; obfuscated or modified reuploads are not official releases.
