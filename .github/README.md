# Laced Plate Armor

Four craftable samurai armor sets for Valheim, each with its own look and playstyle, from light hide and bone to heavy Ashlands plate.

A Valheim mod by Onononoki. Get it on Thunderstore: https://thunderstore.io/c/valheim/p/Onononoki/LacedPlateArmor/

The full description and changelog are in [publishing/package/README.md](../publishing/package/README.md) and [publishing/package/CHANGELOG.md](../publishing/package/CHANGELOG.md).

## Credits

Original idea and designs by Deka.

## Bug reports and feedback

Bug reports and ideas: open an issue at https://github.com/Ononononoki/LacedPlateArmor/issues. If something breaks, please add your mod list and the BepInEx log (`BepInEx/LogOutput.log`).

## Building

Needs the .NET SDK, Valheim and a mod manager profile with BepInEx and Jotunn.

```
dotnet build -c Release -p:ThunderstoreBuild=true -p:GamePath="<Valheim folder>" -p:ProfilePath="<mod manager profile folder>"
```

The dll is built into `bin/Release/net472`. The mod started under the name SamuraiArmorPrototype, its dll and project keep that name.

## License

MIT, see [LICENSE](../LICENSE).
