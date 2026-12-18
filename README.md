# Apogee Implant Suite

RimWorld 1.7 implant mod with Combat Extended support. Requires Harmony and Combat Extended.

## Implants

- **Силовой эндоскелет «Апогей»** — spine implant; adds 60 kg carry weight, 35 bulk, 6 mm RHA body-part protection and reduces incoming damage to 75%. Its abilities are a 3-charge Hydro Dash (one charge recharged every 40 seconds) and a 10-second Neuro-Stimulation.
- **Изотопный суб-насос «Тандем»** — heart implant; raises blood pumping and pain-shock threshold and reduces bleeding. Its emergency circuit can intercept a lethal event once per 24 hours, then applies a six-hour recovery effect.
- **Нейро-реактор «Поток»** — brain implant; adds consciousness and global work speed. Combat kills trigger a 20-minute combat surge; expiry causes neuro-exhaustion.
- **ТХР-9**, **ИПУ-4**, **ШОП-2 «Бастион»**, **КСЛ-3** и **АСП-7** — дополнительные органы и протезы для питания, гранатометной поддержки, стабилизации и нейронной производительности.
- **ЗДТ-4** — височно-теменной РЭБ-модуль с ЭМИ-выжиганием механоидов, турелей и электронных имплантов.

Research unlocks and localized text are intentionally minimal in this first playable version. Install the mod after Harmony and Combat Extended.

## Building

Build `Source/ApogeeImplants.csproj` with the RimWorld 1.7 `Managed` directory set as `GameManagedDir`, for example:

```sh
dotnet build Source/ApogeeImplants.csproj -p:GameManagedDir="/path/to/RimWorldLinux_Data/Managed"
```

The compiled assembly is copied to `Assemblies/`.
