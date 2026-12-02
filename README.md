# Coin Clip Fix

A BepInEx 5 plugin for Slots & Daggers that fades coins that overlap the UI.

## Features

- Coins that overlap the UI fade out with a dither pattern and fade back in if they stop blocking the UI
- The more of a coin the UI covers the more transparent it gets
- Coin physics and behavior are not changed
- The opacity, fade speed and shadow behavior can be changed in the config file

## Install

1. Install BepInEx 5 into the game folder.
2. Copy `CoinClipFix.dll` into `BepInEx/plugins/CoinClipFix/`.
3. Launch the game.

## Build

1. Install Unity 6000.2.6f2 through Unity Hub.
2. In Unity Hub choose **Add > Add project from disk** and select `Unity/ShaderBuilder`.
3. In the Unity menu bar choose **Coin Clip Fix > Build Bundle**. This writes `Resources/coinclipfix.bundle` in the repo.
4. Create a `libs/` folder next to the `.csproj` and copy in these DLLs from `Slots and Daggers_Data/Managed`: `Assembly-CSharp`, `UnityEngine`, `UnityEngine.CoreModule` and `UnityEngine.AssetBundleModule`. BepInEx and Harmony come from the `BepInEx.Core` NuGet package.
5. Run `dotnet build -c Release`. The package is written to `dist/`.
