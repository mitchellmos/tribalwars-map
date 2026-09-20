## TWAUMM

TribalWars Auto-Updating Map maker

### Requirements

This project requires the following:

```
.NET 10 SDK or Visual Studio 2026 (18.0+)
```

### Supported Maps

Top Tribes, Top OD Tribes, Top ODA Tribes, Top ODD Tribes, Top Conquering Tribes, Top Losing Tribes

Top Players, Top OD Players, Top ODA Players, Top ODD Players, Top Conquering Players, Top Losing Players

### How to Build

Simply open the provided `TWAUMM.sln` file and build targeting whatever configuration you want.

### World Registry

Worlds are loaded at startup from the shared [Tribal Wars configuration registry](https://github.com/mitchellmos/tribalwars-config). The registry URL is set through `worldRegistryUrl` in `TWAUMM/config.json`; the local config only contains repository-specific output and color settings.

Every listed market is supported. A world becomes active when its `startsAt` timestamp is reached. Its conquer-map duration uses `durationDays` when present and otherwise falls back to the registry's `defaultDurationDays`.

The generator exits before touching map output if the registry is unavailable, malformed, uses an unsupported schema version, or contains no active worlds. World additions and removals should be made in the shared configuration repository rather than in this repository.

The daily deployment workflow copies generated maps to `maps-website`, runs its tests and `npm run build`, and commits the updated images, world pages, navigation, and map metadata together. Shared registry changes are picked up on the next successful scheduled run; no manual website rebuild is needed. A failed website test or build prevents publishing incomplete output.

### Failure notifications

Set the optional `DISCORD_WEBHOOK_URL` environment variable to an HTTPS Discord webhook URL to receive an alert when a world fails and a summary after a run with failures. A failed world does not prevent the remaining active worlds from being processed, but the process exits with code `1` after the run so scheduled jobs still report the failure. Discord delivery errors are logged and never stop map generation.

### Third-party assets

Map text is rendered with Noto Sans. The bundled font files are licensed under the SIL Open Font License 1.1; see `THIRD-PARTY-LICENSES/NotoSans-OFL.txt`.
