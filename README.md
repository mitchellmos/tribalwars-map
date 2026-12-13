# Tribal Wars Map Generator

A C# and .NET 10 application that turns Tribal Wars world data into PNG maps. It visualizes player and tribe rankings, continental dominance, village conquests and losses, and barbarian villages. The maps are published to the Superdog Maps website.

[Live maps](https://superdogmaps.com/) · [World registry](https://github.com/mitchellmos/tribalwars-config) · [Website source](https://github.com/mitchellmos/maps-website)

## How it works

1. Load and validate the shared world registry, then select worlds whose UTC start time has passed.
2. Read player, tribe, village, and conquest data from each world. Use the world’s configured lookback, or the registry default, to calculate recent gains and losses from changes in village ownership.
3. Render maps with ImageSharp and write them to `TWAUMM/maps/<world-id>/` with the default configuration.

The generator checks the registry before creating or updating map output. If a world fails during processing, the generator records the failing stage, continues with the other worlds, and exits with code `1` so the deployment fails before syncing. Set `DISCORD_WEBHOOK_URL` to receive per-world alerts and a failure summary.

## Run locally

Requires the .NET 10 SDK. Map generation needs network access to the registry and game servers.

```bash
git clone https://github.com/mitchellmos/tribalwars-map.git
cd tribalwars-map
dotnet test TWAUMM.sln -c Release
cd TWAUMM
dotnet run -c Release
```

Run the application from `TWAUMM/` so it can read [`config.json`](TWAUMM/config.json). The config defines the registry URL, output directory, and rendering palette. World membership and lookback overrides are maintained in the shared registry.

## Deployment

The [GitHub Actions workflow](.github/workflows/deploy-maps.yml) runs daily at 03:10 UTC and can also be started manually. It tests and runs the generator, synchronizes PNGs into the website repository, and tests and rebuilds the site before publishing. The generated images, pages, navigation, and metadata are committed together. The workflow uses the `TARGET_REPO_PAT` Actions secret to write to the website repository.

## Credits and license

This project builds on [TWAUMM by krogenth and contributors](https://github.com/krogenth/TWAUMM). This version integrates the shared world registry and website deployment pipeline and includes net-ownership conquest and loss maps and per-world failure reporting.

The code is licensed under [Apache 2.0](LICENSE). The bundled Noto Sans fonts are distributed under the [SIL Open Font License 1.1](THIRD-PARTY-LICENSES/NotoSans-OFL.txt).
