# Apogee Implant Suite

RimWorld 1.7 implant mod with Combat Extended support. Requires Harmony and Combat Extended.

## Implants

- **Силовой эндоскелет «Апогей»** — spine implant; adds 20% consciousness, 60 kg carry weight, 35 bulk, 6 mm RHA body-part protection and reduces incoming damage to 75%. Its abilities are a 3-charge Hydro Dash (one charge recharged every 40 seconds) and a 15-second Neuro-Stimulation with 15% stronger bonuses.
- **Изотопный суб-насос «Тандем» / РГН-2 «Дублер»** — это один и тот же heart implant под новым и прежним названием; raises blood pumping and pain-shock threshold and reduces bleeding. Its emergency circuit can intercept a lethal event once per 24 hours, then applies a six-hour recovery effect.
- **Нейро-реактор «Поток»** — brain implant; adds consciousness and global work speed. Combat kills trigger a 20-minute combat surge; expiry causes neuro-exhaustion.
- **ТХР-9**, **ИПУ-4**, **ШОП-2 «Бастион»**, **КСЛ-3** и **АСП-7** — дополнительные органы и протезы для питания, гранатометной поддержки, стабилизации и нейронной производительности.
- **ЗДТ-4** — височно-теменной РЭБ-модуль с ЭМИ-выжиганием механоидов, турелей и электронных имплантов.
- **Визуальные эффекты** — анимированные импульсы нейростимуляции, выжигания ЗДТ-4 и след гидро-рывка.

Research unlocks and localized text are intentionally minimal. Install the mod after Harmony and Combat Extended.

## Important: build the C# assembly before playing

The repository ZIP contains the source code, not `Assemblies/ApogeeImplants.dll`. Custom implant abilities and components will not load until you build that DLL against the game libraries from your own RimWorld installation. Do not copy game DLLs into this repository or upload them.

On Windows, run `scripts/build.ps1` from the extracted mod folder. To specify a non-default game installation:

```powershell
.\scripts\build.ps1 -ManagedDir "D:\SteamLibrary\steamapps\common\RimWorld\RimWorldWin64_Data\Managed"
```

The build script places the result in `Assemblies/ApogeeImplants.dll`. Keep that file in the mod folder you install into `Mods`.

## Building

Build `Source/ApogeeImplants.csproj` with the RimWorld 1.7 `Managed` directory set as `GameManagedDir`, for example:

```sh
dotnet build Source/ApogeeImplants.csproj -p:GameManagedDir="/path/to/RimWorldLinux_Data/Managed"
```

The compiled assembly is copied to `Assemblies/`.
