# WOL Gateway

A Windows Wake-on-LAN gateway that translates incoming UDP magic packets into directed broadcasts on a selected outgoing network adapter. Useful when a Moonlight client and the target PC's wake-capable Ethernet adapter are on different subnets.

**Status: 0.1.0 alpha.** Source code and automated Windows build, installer and service lifecycle tests are provided. Check Actions for actual build results. Real-machine wake, reboot recovery and VPN routing still require validation. Windows x64 only for this build; no code-signing certificate.

## Install

1. Download WOL-Gateway-Setup.exe from Releases (when an alpha release is available) or the successful Windows build artifact under Actions.
2. Run the installer as administrator. It installs the manager and registers the Windows service under LocalService, but does not start listening yet.
3. Open WOL Gateway from the Start menu. Configure allowed source IPv4 CIDRs and UDP listen port (normally 9). Only permit trusted local subnets or specific VPN clients.
4. Add a row for each incoming MAC to forward. Enter a device name, incoming MAC, destination MAC and destination UDP port. Select the target row and the gateway's outgoing adapter, optionally enter the target PC's IPv4 address, and calculate the broadcast. The outgoing adapter must be directly attached to the target subnet. Repeat a row for a second incoming MAC if needed.
5. Export a JSON backup, then click Save and activate service. The application creates its own restricted firewall rule and configures automatic startup. Use Service status and View relay log to verify.
6. Send a test wake to the selected target, then test from the actual client. Verify wake after suspend and shutdown, and again after rebooting the gateway without logging in.

The target's BIOS, network adapter and operating system must already support Wake-on-LAN. The application does not modify static IPs, BIOS, router, VPN or target driver settings. Target IPv4 is used to validate the subnet; wake is by MAC and directed broadcast, not by target IP.

## Example (fictional addresses)

Gateway ingress LAN: 192.0.2.0/24. Gateway outgoing adapter: 198.51.100.1/24. Target PC outgoing Ethernet: 198.51.100.2. A client sends UDP port 9 to the gateway's ingress IP or LAN broadcast, with incoming MAC 02:00:00:00:00:01. The gateway sends a magic packet for destination MAC 02:00:00:00:00:02 to 198.51.100.255.

## Migration from an existing relay

The installer does not stop or remove unrelated services, tasks or firewall rules. Two exclusive listeners cannot share UDP port 9. To test alongside an existing relay, choose a different listening port, e.g. 39009, and use a configurable wake client. For Moonlight, stop your old relay manually before activating WOL Gateway on UDP 9. Keep the old task and script until the new service is validated. To roll back, stop WOL Gateway using its manager, then restart the old relay.

## VPN

Unicast to the gateway VPN IPv4 address, using the configured port and an allowed sender address (prefer /32). The tunnel must already route and permit traffic. The app does not set up VPNs or expose router ports. Magic packets have no cryptographic authentication: use a trusted VPN and restrictive ACLs.

## Backup and removal

Export JSON before uninstalling or reinstalling Windows. After reinstall, import the JSON, reselect outgoing adapters if their IP/prefix changed, and save/activate. The manager validates the actual adapter and calculated broadcast. Protect your backup: it contains network information.

Uninstall via Windows Apps or Start menu. The installer removes its own service and firewall rule but keeps ProgramData/WolGateway data. For reinstall, export and move the retained directory first. This alpha intentionally does not support in-place upgrades.

## Architecture / security

- C# .NET 10, WPF manager, Windows service under LocalService.
- Strict 102-byte magic packet format, IPv4 source allowlist, broadcast constrained to an installed outgoing interface, self-packet suppression and per-mapping cooldown.
- Restricted ProgramData directory and Program Files binaries. Firewall rule scoped to service executable and allowed sources. Manager requires administrator privileges to apply configuration.
- Logs capped approximately at 1 MiB plus one rotated file. Configuration changes require reactivation; a failed activation leaves the new service disabled, so correct the configuration and apply again.
- No cloud service, telemetry, Docker or router port forwarding.

## Development

Run `dotnet run --project tests/WolGateway.Tests -c Release`. Windows builds publish self-contained x64 binaries for both manager and service. Inno Setup builds the installer; the Windows workflow tests its installation, service activation, firewall and uninstall. Automated tests cannot demonstrate physical target wake or actual boot recovery.

## License

MIT.
