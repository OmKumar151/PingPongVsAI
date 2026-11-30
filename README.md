# Neon Pong

A table tennis game for phones, made in Unity. You can play alone against the computer or with up to four people on one screen. Coins you win in matches buy skins and themes.

## Game modes

| Mode | Players | How it works |
|---|---|---|
| **1 Player** | You vs CPU | The first side to reach the points target wins. The CPU can be set to Easy, Normal or Hard. |
| **2 Players** | 1 vs 1 | Two people play on the same screen, one at each end. |
| **2 vs 2** | Doubles | Each team has two paddles on its goal line, one for the top half and one for the bottom half. Four thumbs, four screen corners. |
| **4 Players** | Free for all | A square arena with one player on each side. Each player has 3 lives. When a player runs out, their goal is walled off. The last player left wins. |

**Controls:** touch your paddle, or anywhere in its lane, and drag. Several fingers at once work. In the Unity editor you can use the mouse instead.

## Features

- **Fits any screen size.** The camera and the menus adjust to the device's aspect ratio. Buttons stay clear of notches and rounded corners.
- **Settings:** sound volume, CPU difficulty, points to win (3, 5, 7 or 11) and vibration. They are saved on the device.
- **Coins:** you earn coins after every match.

  | Result | Coins |
  |---|---|
  | Beat the CPU on Easy | 25 |
  | Beat the CPU on Normal | 50 |
  | Beat the CPU on Hard | 100 |
  | Lose to the CPU | 10 |
  | Any multiplayer match | 20 |

- **Skins and themes: 50 in all.** Skins change the ball, its trail and your paddle. Themes change the table.

  | How you get it | Count |
  |---|---|
  | Unlocked from the start | 3 |
  | Earned through achievements | 10 |
  | Bought with coins | 19 |
  | Paid for with real money | 20 |

  The free items are the Classic skin and two themes: Classic Table (the default) and Neon Grid.
- **10 achievements:**

  | Achievement | What you do |
  |---|---|
  | First Victory | Beat the CPU |
  | Giant Slayer | Beat the CPU on Hard |
  | Flawless | Beat the CPU without letting in a goal |
  | Rally Rookie | Hit a 10-shot rally |
  | Rally Master | Hit a 25-shot rally |
  | Speed Demon | Hit the ball at top speed |
  | Teamwork | Finish a 2 vs 2 match |
  | Party Time | Finish a 4 player match |
  | Veteran | Play 25 matches |
  | Big Earner | Earn 1,000 coins in total |

## Getting started

Requirements:
- **Unity 6000.0.30f1** (Unity 6). Other Unity 6 versions will probably work.
- **Universal Render Pipeline (2D)**, **uGUI** (which includes TextMeshPro in Unity 6) and the **Input System** package. All three are already in `Packages/manifest.json`, so Unity installs them when you open the project.

Steps:
1. Clone the repository.
   ```
   git clone https://github.com/OmKumar151/PingPongVsAI.git
   ```
2. Open the folder in Unity Hub.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

To play on a phone, go to **File → Build Settings** and switch to Android or iOS. The game only runs in landscape.

## Project structure

```
Assets/
├── Scripts/        Game code: Paddle, Ball, Goal, GameManager, menus, shop, saving
├── Editor/         GameBuilder: builds the scenes, prefabs and shop items
├── Prefabs/        Paddle, Ball, Wall, Goal, ShopCard
├── Scenes/         MainMenu (build index 0), Game (build index 1)
├── Cosmetics/      The 50 skins and themes, plus Catalog.asset
├── Art/Sprites/    White and grey sprites, colored in Unity
└── Sounds/Neon/    Sound effects
```

### The scenes are generated

The scenes, prefabs and shop items are created by an editor script, not built by hand. To rebuild them, use these menu items:

| Menu item | What it rebuilds |
|---|---|
| **Tools → Neon Pong → Build Everything** | Both scenes |
| **Tools → Neon Pong → Build Game** | The Game scene only |
| **Tools → Neon Pong → Build Main Menu** | The MainMenu scene only |

> ⚠️ Rebuilding overwrites any changes you made to the scenes by hand. Skins and themes in `Assets/Cosmetics` are only created if they're missing, so your changes to them are kept. The exception is when the builder's catalog version number goes up: then they are recreated.

### Tuning

Most settings can be changed in the Inspector, with no code changes:

- **Paddles:** speed, range, touch area and CPU behavior.
- **Ball:** starting speed, how much it speeds up per hit, and top speed.
- **GameManager:** lives, CPU difficulty values and coin rewards.
- **Skins and themes** (`Assets/Cosmetics`): name, colors, price, how it's unlocked, and the **Glow** and **Bloom** strength.

### Resetting progress

Coins, purchases and achievements are saved with PlayerPrefs. To start fresh in the editor, use **Edit → Clear All PlayerPrefs**. This also resets your settings.

## Real-money purchases

Real-money items are **not connected to a store yet.**

| Where the game runs | What happens |
|---|---|
| The Unity editor or a development build | The item unlocks for free, marked "TEST MODE". |
| A release build | The purchase is refused. |

To take real payments:
1. Install Unity In-App Purchasing.
2. Set up Google Play Console and App Store Connect products. Each product ID must match the `productId` of its item.
3. Finish the hook-up in `Assets/Scripts/RealMoneyStore.cs`. The comments in that file list the steps.
