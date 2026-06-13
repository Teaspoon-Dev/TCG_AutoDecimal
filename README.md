# AutoDecimal - Fast Checkout and Pricing

A Quality of Life mod that streamlines numpad inputs for checkout and price setting by automatically handling the decimal point, saving you repetitive keystrokes.

## Features

This mod includes two independent features. Both features are enabled by default and can be toggled on or off via the in-game BepInEx configuration menu.

### 1. Smart Checkout (Credit Card Counter)
When ringing up customers paying with credit cards, the mod tracks the target total. As you type, it intelligently infers when you've finished typing the dollar amount and automatically inserts the decimal point for you. 
- Example: If the total is `$13.56`, typing `1`, `3`, `5`, `6` will format to `$13.56`. 
- Whole dollar amounts (like `$13.00`) are ignored, letting you type `1`, `3`, and hit confirm exactly as you do in the vanilla game.

### 2. Fast Pricing (Price Setting Screens)
When setting prices for single cards, bulk boxes, or play tables, the input fields now behave like a traditional cash register. You no longer need to type a decimal point.
- Typing `1` `2` `3` results in `$1.23`. 
- Typing `4` `5` `0` `0` results in `$45.00`.

## Installation
1. Install [BepInEx](https://github.com/BepInEx/BepInEx) for TCG Card Shop Simulator.
2. Download the latest release of this mod.
3. Extract `TCG_AutoDecimal.dll` into your `BepInEx/plugins/` folder.

## Source Code
This mod is open-source. View the code or report issues on GitHub:
[GitHub - Teaspoon-Dev/TCG_AutoDecimal](https://github.com/Teaspoon-Dev/TCG_AutoDecimal)
