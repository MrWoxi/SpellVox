# SpellVox

Что произойдёт, если пробить огненным шаром стену на границе двух чанков? В этом учебном прототипе на Unity я хотел разобраться, как устроен разрушаемый мир и как связать изменения геометрии с эффектами заклинаний.

[![Разрушение башни в SpellVox](https://mrwoxi.github.io/posters/20.jpg)](https://mrwoxi.github.io/video/20.mp4)

[Разрушение башни · 1:06](https://mrwoxi.github.io/video/20.mp4) · [Огненный снаряд · 0:22](https://mrwoxi.github.io/video/15.mp4) · [Кратер · 0:18](https://mrwoxi.github.io/video/16.mp4)

## Что я пробовал

- Сначала хранил блоки в трёхмерном массиве, затем перешёл на одномерный и вынес пересчёт координат в отдельный класс. В отдельной ветке попробовал октодерево.
- Разбил мир на чанки. Вынес расчёт меша в фоновую задачу и ограничил количество одновременных расчётов. Экспериментировал с проверкой связности блоков после разрушения.
- В Shader Graph и VFX Graph настраивал вид снаряда, вспышки и частицы при попадании. Хотел, чтобы по эффекту было понятно, где именно заклинание изменило поверхность.

В итоге получилась песочница, в которой можно строить и разрушать воксельное окружение с помощью магии. Это тестовый проект. Часть опытов я оставил в отдельных ветках, поэтому ролики показывают разные стадии разработки.

## Где что лежит

| Ветка | Эксперимент |
| --- | --- |
| [main](https://github.com/MrWoxi/SpellVox/tree/main/Assets/Scripts) | Основной прототип, чанки и заклинания |
| [OctoTree](https://github.com/MrWoxi/SpellVox/tree/OctoTree) | Хранение блоков в октодереве |
| [GenerationTower](https://github.com/MrWoxi/SpellVox/tree/GenerationTower) и [GenerationTower_experement](https://github.com/MrWoxi/SpellVox/tree/GenerationTower_experement) | Сборка башен из модулей с совместимыми гранями |
| [MagicWand](https://github.com/MrWoxi/SpellVox/tree/MagicWand) и [Луч_Смерти](https://github.com/MrWoxi/SpellVox/tree/Луч_Смерти) | Жезл и разрушение лучом |
| [gameCycle](https://github.com/MrWoxi/SpellVox/tree/gameCycle) | Противники, здоровье и мана |
| [Menu](https://github.com/MrWoxi/SpellVox/tree/Menu) | Меню, кнопки и звуки |

## Запуск

Открой папку проекта из ветки `main` в Unity Hub с редактором **6000.5.6f1**. После импорта открой `Assets/Scenes/SampleScene.unity` и нажми Play.

[Другие эксперименты в Unity](https://mrwoxi.github.io/)
