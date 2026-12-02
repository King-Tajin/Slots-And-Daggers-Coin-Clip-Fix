# Coin Clip Fix

Fades coins that overlap the UI in Slots & Daggers.

## Features

- Coins that overlap the UI fade out with a dither pattern and fade back in if they stop blocking the UI
- The more of a coin the UI covers the more transparent it gets
- Coin physics and behavior are not changed
- The opacity, fade speed and shadow behavior can be changed in the config file

## Installation

Install with a mod manager such as r2modman or the Thunderstore Mod Manager, then launch the game.

Manual install: install BepInEx 5 into the game folder, then copy `CoinClipFix.dll` into `BepInEx/plugins/CoinClipFix/`.

## Configuration

Launch the game once to generate the config file at `BepInEx/config/com.king_tajin.coinclipfix.cfg`.

| Setting | Default | Description |
| --- | --- | --- |
| Enabled | true | Fade coins that overlap the UI so they do not clip into it |
| LightOverlap | 0.75 | Opacity of a coin that only slightly overlaps the UI |
| FullOverlap | 0.2 | Opacity of a coin that is completely covered by the UI, coins in between blend between the two values |
| FadeSpeed | 3 | How quickly coins fade in and out, in opacity per second |
| DitherShadows | true | Dither the shadows of faded coins to match the coin. When off, faded coins cast no shadow |

## Source

https://github.com/King-Tajin/Slots-And-Daggers-Coin-Clip-Fix

Licensed under the MIT License.
