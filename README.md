# Lucky 777 Slots — Unity 6 2D Slot Machine

A browser-playable 2D casino-style 3-reel slot machine game built with **Unity 6 (`6000.4.8f1`)** and **C#**, featuring smooth coroutine-driven vertical reel animations, weighted offline RNG, virtual currency betting, procedural WebGL-safe audio, and a responsive UI layout.

---

## 1. Game Overview

Lucky 777 Slots is a 3-reel, 3-row-visible classic arcade slot machine with a single center horizontal payline. Outcomes are pre-calculated using weighted `UnityEngine.Random` before each spin begins, ensuring the animated reel stops always match the evaluated payout.

---

## 2. Gameplay Instructions

1. **Starting Balance**: You begin with **$1,000** in virtual coins (no real-money transactions).
2. **Select Bet**: Use the **`<`** and **`>`** buttons to choose a bet (`$5`, `$10`, `$25`, `$50`, or `$100`).
3. **Spin**: Click **SPIN**, click the **slot machine lever** on the right side of the cabinet, or press **`Space`** to spin.
4. **Winning**: Match symbols on the **center horizontal payline**:
   - **3 × Red 7** → **20× Bet** (Jackpot)
   - **3 × Gold Bell** → **10× Bet**
   - **3 × BAR** → **6× Bet**
   - **3 × Cherry** → **4× Bet**
   - **Exactly 2 × Cherry** (any two reels on the center line) → **2× Bet**
   - **Other combinations** → **0×**
5. **Paytable & Controls**:
   - **PAYTABLE**: Opens/closes the payout rules modal.
   - **SOUND: ON / OFF**: Toggles procedural sound effects.
   - **RESET**: Opens a confirmation modal to refill your balance back to `$1,000`.

---

## 3. Bonus Features

- **3-Reel Vertical Scrolling**: `RectMask2D`-clipped reel strips with anticipation kick, smooth acceleration, `EaseOutBack` mechanical stop bounce, staggered reel stopping, and center-row focus dimming.
- **Deterministic Outcome Mapping**: Weighted RNG selects outcomes prior to spin animation so visual results always match payout calculations.
- **Spin Lock & Double-Payout Prevention**: `GameState` state machine blocks overlapping spins, rapid button mashing, and bet changes while reels are in motion.
- **Winning Symbol Highlighting**: Winning center-line symbols pulse and glow after a winning spin.
- **Procedural WebGL Audio**: Synthesized retro casino SFX (button clicks, spin start, staggered reel-stop thuds, win/jackpot arpeggios, insufficient balance buzz) generated via `AudioClip.Create`.
- **Responsive UI**: `1920×1080` `CanvasScaler` (`Expand` mode) with edge-anchored top/bottom bars for desktop browsers (`16:9`, `16:10`, etc.).

---

## 4. Technologies Used

- **Engine**: Unity `6000.4.8f1` (Unity 6)
- **Language**: C#
- **UI & Input**: `com.unity.ugui` (`2.0.0`), `com.unity.inputsystem` (`1.19.0`)
- **2D Tooling**: `com.unity.feature.2d` (`2.0.2`)
- **Target Platform**: WebGL (HTML5 / WebAssembly)

---

## 5. Project Architecture

```text
Assets/Scripts/
├── Core/
│   ├── GameManager.cs            # Coordinates GameState, input, economy, slot spins, audio, and UI
│   └── GameState.cs              # Idle, Spinning, Evaluating, PopupOpen
├── Slot/
│   ├── SlotMachineController.cs  # Weighted RNG outcome generation & staggered reel coordination
│   ├── ReelController.cs         # Individual reel strip scrolling, easing, landing & highlight pulse
│   ├── WinCalculator.cs          # Center payline evaluation (3-of-a-kind & 2-Cherry bonus)
│   └── PayoutManager.cs          # Virtual balance, bet steps, deductions, credits, and reset
├── Data/
│   └── SymbolData.cs             # ScriptableObject defining symbol sprite, RNG weight, and multipliers
├── UI/
│   └── UIManager.cs              # HUD displays, button listeners, lever animation, and popups
├── Audio/
│   └── AudioManager.cs           # Procedural WebGL-safe SFX synthesis and mute toggle
└── Editor/
    ├── SlotMachineSetup.cs       # Generates SymbolData assets, Reel prefab, and wired SlotMachine scene
    └── SlotMachineVerification.cs# Automated verification tests for all win/loss combos & balance math
```

---

## 6. Folder Structure

```text
UnitySlot/
├── Assets/
│   ├── Prefabs/                  # Reel.prefab
│   ├── Scenes/                   # SlotMachine.unity, SampleScene.unity
│   ├── ScriptableObjects/        # Symbol_7, Symbol_Bell, Symbol_Bar, Symbol_Cherry
│   ├── Scripts/                  # Modular C# source code
│   └── Slot Machine/             # Supplied 2D sprite assets
├── Build/
│   └── WebGL/                    # WebGL build output (placed here on build)
├── Packages/
├── ProjectSettings/
├── .gitignore
└── README.md
```

---

## 7. How to Open the Unity Project

1. Open **Unity Hub** and add the `UnitySlot` folder using **Unity `6000.4.8f1`**.
2. Open `Assets/Scenes/SlotMachine.unity` (or run **`Slot Machine > Build Complete Slot Machine Game`** from the top menu to regenerate/rewire the scene and assets).
3. Run **`Slot Machine > Run Logic Self-Test`** to execute the payout and balance verification tests in the Console.
4. Press **Play** in the Editor to play.

---

## 8. How to Run the WebGL Build

1. Build WebGL in Unity via **`File > Build Profiles > WebGL > Build`** into `Build/WebGL/`.
2. Serve `Build/WebGL/` over HTTP (browsers block `file://` WebGL loading due to CORS). For example, using Python:
   ```bash
   cd Build/WebGL
   python -m http.server 8000
   ```
3. Open `http://localhost:8000` in a desktop browser.

---

## 9. Thought Process / Development Approach

1. **Asset Inspection & Layout**: Audited all supplied sprites and `.meta` slice rects to align the 3 reel windows, cabinet bezel, and animated lever accurately.
2. **Modular Architecture**: Separated RNG/win rules (`WinCalculator`, `SymbolData`), economy (`PayoutManager`), reel animation (`ReelController`), UI (`UIManager`), audio (`AudioManager`), and orchestration (`GameManager`).
3. **Incremental Verification**: Verified all payout combinations and balance equations via `SlotMachineVerification`, and adjusted `CanvasScaler` (`Expand`) and edge anchors for `16:10` / `16:9` WebGL viewports.

---

## 10. Known Limitations

- **Single Center Payline**: Evaluates only the middle horizontal row across the 3 reels (diagonal/top/bottom paylines are not active).
- **Virtual Currency Only**: Balance resets to `$1,000` on reload (no persistent server or `PlayerPrefs` save).
- **Procedural Audio**: Uses synthesized WebGL-compatible SFX since no external audio files were included in the supplied asset pack.
