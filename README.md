# Apogee Implant Suite

RimWorld 1.7 implant mod with Combat Extended support. Requires Harmony and Combat Extended.

## Implants

- **Силовой эндоскелет «Апогей»** — spine implant with 150% part efficiency; adds 20% consciousness and multiplies movement and global work speed by 1.25, adds 60 kg carry weight and 35 bulk, grants 6 mm RHA body-part protection, and reduces incoming damage to 75%. Its abilities are a 3-charge Hydro Dash (one charge recharged every 40 seconds) and a 15-second Neuro-Stimulation with +75% movement speed and 15% stronger bonuses.
- **Изотопный суб-насос «Тандем» / РГН-2 «Дублер»** — это один и тот же heart implant под новым и прежним названием; provides 160% blood pumping, raises pain-shock threshold and reduces bleeding. Its emergency circuit triggers after 33% total health loss or when downed, once per 24 hours, then applies a six-hour recovery effect.
- **Нейро-реактор «Поток»** — brain implant; adds consciousness and global work speed. Combat kills trigger a 20-minute combat surge; expiry causes neuro-exhaustion.
- **Рука богомола** — искусственная кисть с 200% эффективностью и +25% к парированию; предоставляет отдельный удар рукой вместо укуса: 32 режущего и 8 термического урона с пробитием 28 мм RHA.
- **ТХР-9**, **ИПУ-4**, **ШОП-2 «Бастион»**, **КСЛ-3** и **АСП-7** — дополнительные органы и протезы для питания, гранатометной поддержки, стабилизации и нейронной производительности. ИПУ-4 имеет эффективность 175%, стреляет встроенной 40×46 мм HE-гранатой без расхода боеприпасов и хранит два заряда; каждый заряд восстанавливается за 15 секунд.
- **ЗДТ-4** — височно-теменной РЭБ-модуль с длительной анимацией ЭМИ-выжигания механоидов, турелей, Апогея и других электронных имплантов.
- **Комплекс сопровождения КС-3 «Рой-1»** — пояс, выпускающий три летающих дрона. Они помогают носителю в работе (+15% к глобальной скорости работы), автоматически атакуют видимых врагов снарядами Combat Extended 4×22 мм и восстанавливают уничтоженный аппарат за 2 промышленных компонента и 75 стали.
- **Визуальные эффекты** — анимированные импульсы нейростимуляции, разовый красный импульс при применении ЗДТ-4, эффект выжигания ЗДТ-4 и расширенный след гидро-рывка.
- **Способности** — отдельные иконки; перезарядка и заряды отображаются штатным интерфейсом RimWorld.
- Все импланты и связанные эффекты окрашены в цвет `#99004C` на вкладке здоровья.

Research unlocks and localized text are intentionally minimal. Install the mod after Harmony and Combat Extended.

## C# assembly

The repository includes `Assemblies/ApogeeImplants.dll` for RimWorld 1.7. To rebuild it, use the game libraries from your RimWorld installation. Do not copy game DLLs into this repository or upload them.

On Windows, run `scripts/build.ps1` from the extracted mod folder. The script looks for the standard Steam installation and Harmony mod location. To specify non-default locations:

```powershell
.\scripts\build.ps1 -GameDir "D:\SteamLibrary\steamapps\common\RimWorld" -HarmonyPath "D:\RimWorldMods\Harmony\Current\Assemblies\0Harmony.dll"
```

The game root must contain `Assembly-CSharp.dll`, `Waylith.dll`, and `UnityStubs.dll`; Harmony is loaded from its own mod folder. The build script places the result in `Assemblies/ApogeeImplants.dll`.

## Building

Build `Source/ApogeeImplants.csproj` with the RimWorld 1.7 game root set as `GameDir` and the Harmony DLL path set as `HarmonyPath`, for example:

```sh
dotnet build Source/ApogeeImplants.csproj -p:GameDir="/path/to/Steam/steamapps/common/RimWorld" -p:HarmonyPath="/path/to/Harmony/Assemblies/0Harmony.dll"
```

The compiled assembly is copied to `Assemblies/`.
