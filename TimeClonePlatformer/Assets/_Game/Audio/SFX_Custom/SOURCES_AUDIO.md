# Audio Sources & Layering Ledger (PBLTP304-3)

Seluruh **20 SFX** di folder ini (`SFX_Custom/` / `03_Final_SFX/`) dibuat **100% manual tanpa foley eksternal & tanpa sintesis kode Python**.
- **Bfxr 2 HTML5** (`https://www.bfxr.net/`): **23 file `.wav`** (`Footsteppr Grass/Dirt`, `Rustler`, presets + `Mutate`) → `01_Raw_Bfxr2/`.
- **ChipTone** (`https://sfbgames.itch.io/chiptone`): **11 file `.wav`** (*chime/chord/rumble*) → `02_Raw_ChipTone/`.
- **BandLab Studio** (`https://www.bandlab.com/` — `TimeClone_UI_SFX_Stems`, `120 bpm`): **1 mixdown + 8 slice instrumen gratis** (`Kalimba`, `Glockenspiel`, `Dreamy Bells`) → `02b_Raw_BandLab/`.
- **Bukti Screenshot UI (`04_Bukti_Screenshot_UI/`):** `bfxr_footsteppr_grass_proof.png`, `bfxr_dirt_proof.png`, `bfxr_rustler_proof.png`, `bfxr_ui_proof.png`, `chiptone_ui_proof.png`, **`bandlab_ui_stems_proof.png`**.
- **SoundCraft Master Session (`06_SoundCraft_Session/TimeClone_SFX_Master.scraft`):** **27 track berwarna**, **11 timeline markers**, plugin `eq_7band` & `room_reverb`, self-contained (`Audio Files/`), bounce **`TimeClone_SFX_Showcase.wav` (`12.4s`, `-15.45 LUFS`, peak `-2.17 dBFS`, true peak `-1.30 dBTP`)**.

| Output SFX | Layer & Sumber | Durasi | Centroid | L/M/H (%) |
|---|---|---|---|---|
| `footstep_grass_1..5.wav` | `Bfxr Footsteppr Grass v1..v5` + `Rustler step` (HP 280Hz, LP 9.2kHz) | 0.11–0.13s | 2180–2893 Hz | L < 0.5% |
| `jump.wav` | `Bfxr Rustler jump` + `Grass v3` + airy lift `Bfxr jump` (LP 2.8kHz) | 0.18s | 1973 Hz | 5.9 / 57.1 / 37.1 |
| `head_boost.wav` | `Bfxr Rustler jump` + `Bfxr jump` (+2st) + **`BandLab Glockenspiel E6`** | 0.48s | 3840 Hz | 0.0 / 49.1 / 50.9 |
| `land.wav` | `Bfxr Dirt turf_cushion` + `Rustler land` + double `Grass v2/v4` | 0.17s | 1615 Hz | 6.8 / 64.2 / 29.0 |
| `ui_hover.wav` | **`BandLab Kalimba G5`** + `Bfxr ui_hover` (`-12.5 dBFS`, lembut di headset) | 0.10s | 803 Hz | 0.0 / 99.4 / 0.7 |
| `ui_click.wav` | **`BandLab Kalimba C5`** + `Bfxr ui_click` | 0.15s | 640 Hz | 2.4 / 93.0 / 4.6 |
| `ui_toggle.wav` | **`BandLab Kalimba C5→G5`** + `Bfxr ui_hover` | 0.51s | 807 Hz | 0.0 / 98.2 / 1.8 |
| `button_cyan.wav` | `Bfxr Bitnoise` + **`BandLab Glockenspiel E6`** + echo | 0.49s | 3817 Hz | 3.0 / 42.4 / 54.6 |
| `button_amber.wav` | `Bfxr Bitnoise` (-3st) + **`BandLab Kalimba G5→C5`** + echo | 0.59s | 895 Hz | 1.1 / 88.2 / 10.7 |
| `gate_open.wav` | `Bfxr gate_rumble` (LP 1.8kHz) + `Bfxr key_pickup` (-6st) + reverb | 0.66s | — | — |
| `key_time_immune.wav` | **`BandLab Glockenspiel C6-E6-G6`** + **`Dreamy Bells`** + `Bfxr key_pickup` | 0.94s | 3471 Hz | 8.5 / 45.3 / 46.2 |
| `loop_rewind.wav` | `Bfxr rewind_sweep` (reversed + forward) + reverb | 0.57s | — | — |
| `cannon_fire.wav` | `Bfxr cannon_fire` (`Punch 85%`) + `Bfxr land` (-6st) | 0.26s | — | — |
| `cannon_shield_block.wav` | `Bfxr cannon_fire` (LP 1.7kHz) + `Bfxr head_boost_layer` (-2st) | 0.17s | — | — |
| `hazard_hit.wav` | `Bfxr land` (-4st) + `Bfxr button_press` + `Bfxr rewind_sweep` (reversed) | 0.18s | — | — |
| `win_portal.wav` | **`BandLab Glockenspiel C5-E5-G5-C6`** + **`Dreamy Bells`** + `Bfxr win_arpeggio` | 1.68s | 3996 Hz | 0.0 / 12.7 / 87.2 |

> **Standar Visitasi 2:** Volume BGM dijaga di kisaran `0.50–0.60` di Unity agar nyaman di headset.
