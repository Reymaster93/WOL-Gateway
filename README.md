# WOL Gateway

Open-source Windows Wake-on-LAN relay for forwarding magic packets between network interfaces.

## Status
Pre-alpha specification; no working installer yet.

## Planned features
- Windows service with automatic startup before login.
- WPF manager for multiple computers, mapping incoming MAC addresses to target MAC addresses and outgoing IPv4 interfaces and broadcast destinations.
- UDP broadcast/unicast, strict packet validation and source allowlists.
- Opt-in VPN support, restricted firewall rules, administrator-only configuration.
- JSON backup/restore, diagnostic logs, manual wake test.
- Installer, clean uninstall and automated Windows builds/tests.

## Architecture
C# / .NET 10 LTS; separate core, Windows service and WPF manager. Protect binaries and ProgramData configuration with ACLs. Detect port conflicts and never silently replace existing services. Use fictional network addresses in examples.

## Acceptance criteria
Test malformed packets, source restrictions, multiple mappings, outgoing interface selection, broadcast/unicast, startup without login, restart recovery, and real hardware wake from S3/S5. VPN routing requires separate validation. Existing relay remains unchanged until migration is approved.

## License
MIT planned.
