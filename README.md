# PinoyPoly

PinoyPoly is a Filipino-themed property trading board game built with **Godot 4** and **C#**. Players roll dice, move around a 40-space board, buy streets and services, collect rent, build houses and hotels, and try to become the last financially solvent player.

The board is inspired by the classic Monopoly-style experience and features recognizable Philippine locations and local card themes.

## Features

- 2–4 players, with human or AI-controlled turns
- 40-space board with streets, railroads, utilities, taxes, jail, and special cards
- Property buying and rent collection
- Houses and hotels with even-building rules
- Chance and Community Chest-style cards with Filipino-themed effects
- Player money HUD, turn controls, dice, sound effects, and music
- Victory screen with replay and navigation options

## Requirements

- [Godot Engine 4.7](https://godotengine.org/) with C#/.NET support
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Getting Started

1. Clone the repository:

   ```bash
   git clone https://github.com/medinarmat03-afk/PINOYPOLYVersionko.git
   cd PINOYPOLYVersionko
   ```

2. Open `project.godot` in Godot 4.7.
3. Restore and build the C# project:

   ```bash
   dotnet build PinoyPoly.sln
   ```

4. Start the game from Godot using **F6** or the Run Project button.

## How to Play

1. Start from the main menu and open **Player Selection**.
2. Choose 2–4 players. Players after the first can be set to **BOT** mode.
3. Roll the dice when prompted and move around the board.
4. Buy unowned properties or pay rent when landing on another player's property.
5. Complete a street color group to unlock building options.
6. Manage money carefully to avoid bankruptcy.
7. The final remaining solvent player wins.

## Controls

- Use the mouse to navigate menus and interact with the board.
- Click the dice or press the configured roll key to roll.
- Use the property popup to buy properties or build houses and hotels.

## Project Structure

The core game logic is organized into C# systems, including:

- `BoardData.cs` - board spaces and property data
- `BoardManager.cs` - board state and scene coordination
- `TurnController.cs` - turn flow and game rules
- `PlayerManager.cs` - player setup and tokens
- `PropertyManager.cs` - ownership, rent, and property state
- `BuildingManager.cs` - house and hotel rules
- `CardDeck.cs` - Chance and Community Chest cards
- `DiceController.cs` - dice behavior
- `VictoryPopup.cs` - end-game display

## License

This project is currently provided without an explicit license. Please contact the repository owner before reuse or redistribution.