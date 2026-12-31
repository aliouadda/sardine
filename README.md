# Sardine

A 3D survival game made for fun with Unity. Gather, craft, eat, drink and stay alive as long as you can.

## Features

- Randomly generated island terrain (Perlin noise) with trees and other props
- Health, hunger and thirst, which drain faster at night
- Day/night cycle
- Enemies that patrol, chase and attack, and are more dangerous at night
- Tree chopping, loot pickups, inventory and crafting
- Axe and boomerang
- Survival timer with a saved best time

## Controls

| Action | Input |
| --- | --- |
| Move | W A S D |
| Look | Mouse |
| Sprint | Left Shift |
| Jump | Space |
| Pick up item | E |
| Inventory | Tab or I |
| Use / drop item (in inventory) | Left click / right click |
| Crafting | C |
| Draw or holster axe | 1 |
| Swing axe | Left click |
| Throw boomerang | Right click or Q |
| Pause / close menu | Esc |
| Restart after death | R |

## Getting started

1. Install **Unity 6000.6.9f1** through Unity Hub.
2. Clone the repository:
   ```bash
   git clone https://github.com/aliouadda/sardine.git
   ```
3. In Unity Hub, choose **Add project from disk** and select the `sardine` folder.
4. Open `Assets/Scenes/SampleScene.unity` and press **Play**.

## Project structure

| Folder | Contents |
| --- | --- |
| `Assets/Scripts` | Game code (player, enemy, tools, inventory, crafting, UI, map generation) |
| `Assets/Prefabs` | Trees, enemy, items, weapons and walls |
| `Assets/Models` | 3D models |
| `Assets/Scenes` | Game scene |

## Roadmap

- [ ] Sound effects and hit feedback
- [ ] Night-time enemy spawning
- [ ] Craftable campfire
- [ ] Mining rocks with a pickaxe
- [ ] Base building with walls
