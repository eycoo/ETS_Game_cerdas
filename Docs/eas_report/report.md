# Eksperimen DDA ON vs OFF

Dibuat otomatis oleh `Tools/eas_report.py` dari log AutoPilot (`Temp/eas_runs`).

![difficulty](difficulty.png)

![outcomes](outcomes.png)

| run | profil | DDA | PCG | seed | hasil | ruangan | kills | damage | waktu (s) | D akhir | evaluasi |
|---|---|---|---|---|---|---|---|---|---|---|---|
| expert_off | expert | OFF | ON | 4242 | Victory | 5 | 94 | 57 | 198 | 1.00 | 8 |
| expert_on | expert | ON | ON | 4242 | GameOver | 4 | 133 | 192 | 295 | 1.30 | 11 |
| expert_s101 | expert | ON | ON | 101 | GameOver | 4 | 108 | 297 | 340 | 1.00 | 12 |
| expert_s202_off | expert | OFF | ON | 202 | Victory | 5 | 84 | 76 | 210 | 1.00 | 6 |
| human_off | human | OFF | ON | 4242 | Victory | 5 | 93 | 241 | 252 | 1.00 | 10 |
| human_on | human | ON | ON | 4242 | Victory | 5 | 95 | 158 | 264 | 1.05 | 10 |
| human_s101 | human | ON | ON | 101 | Victory | 5 | 116 | 165 | 266 | 1.15 | 10 |
| human_s202_off | human | OFF | ON | 202 | GameOver | 4 | 87 | 176 | 229 | 1.00 | 9 |
| novice_off | novice | OFF | ON | 4242 | Victory | 5 | 90 | 114 | 239 | 1.00 | 9 |
| novice_on | novice | ON | ON | 4242 | GameOver | 2 | 38 | 105 | 148 | 0.75 | 6 |
| novice_s101 | novice | ON | ON | 101 | GameOver | 4 | 80 | 339 | 260 | 0.75 | 10 |
| novice_s202_off | novice | OFF | ON | 202 | GameOver | 3 | 76 | 132 | 205 | 1.00 | 11 |

## expert_off

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 28 | R1 W1 | 0.86 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 44 | R1 W2 | 1.00 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 61 | R2 W1 | 0.92 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 77 | R2 W2 | 0.92 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 97 | R2 W3 | 0.91 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 112 | R3 W1 | 0.94 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 124 | R3 W2 | 0.96 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 138 | R3 W3 | 0.94 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |

## expert_on

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 22 | R1 W1 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 45 | R1 W2 | 0.96 | - | 1.00 -> 1.10 | Skill > 0.75 |
| 66 | R2 W1 | 0.93 | - | 1.10 -> 1.20 | Skill > 0.75 |
| 82 | R2 W2 | 0.91 | - | 1.20 -> 1.20 | Skill > 0.75 (plafon R2 1.20) |
| 103 | R2 W3 | 0.86 | - | 1.20 -> 1.20 | Skill > 0.75 (plafon R2 1.20) |
| 128 | R3 W1 | 0.83 | - | 1.20 -> 1.30 | Skill > 0.75 (plafon R3 1.30) |
| 151 | R3 W2 | 0.73 | - | 1.30 -> 1.30 | Tetap |
| 177 | R3 W3 | 0.66 | - | 1.30 -> 1.30 | Tetap |
| 202 | R3 W4 | 0.77 | - | 1.30 -> 1.30 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 234 | R4 W3 | 0.71 | - | 1.30 -> 1.30 | Tetap |
| 253 | R4 W4 | 0.63 | - | 1.30 -> 1.30 | Tetap |

## expert_s101

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 30 | R1 W1 | 0.84 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 60 | R1 W2 | 0.89 | - | 1.00 -> 1.10 | Skill > 0.75 |
| 83 | R2 W1 | 0.90 | - | 1.10 -> 1.20 | Skill > 0.75 |
| 104 | R2 W2 | 0.85 | - | 1.20 -> 1.20 | Skill > 0.75 (plafon R2 1.20) |
| 131 | R2 W3 | 0.59 | - | 1.20 -> 1.05 | Damage besar |
| 157 | R3 W1 | 0.79 | - | 1.05 -> 1.05 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 180 | R3 W2 | 0.81 | - | 1.05 -> 1.15 | Skill > 0.75 |
| 207 | R3 W3 | 0.86 | - | 1.15 -> 1.25 | Skill > 0.75 |
| 215 | R3 W3 | 0.85 | - | 1.25 -> 1.30 | Skill > 0.75 (plafon R3 1.30) |
| 254 | R4 W2 | 0.71 | - | 1.30 -> 1.30 | Tetap |
| 266 | R4 W3 | 0.45 | - | 1.30 -> 1.15 | HP < 30% (mid-wave) |
| 278 | R4 W4 | 0.55 | - | 1.15 -> 1.00 | HP < 30% |

## expert_s202_off

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 25 | R1 W1 | 0.91 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 42 | R1 W2 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 57 | R2 W1 | 0.96 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 74 | R2 W2 | 0.87 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 96 | R2 W3 | 0.88 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 128 | R3 W2 | 0.86 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |

## human_off

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 20 | R1 W1 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 40 | R1 W2 | 0.92 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 55 | R2 W1 | 0.84 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 78 | R2 W2 | 0.83 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 98 | R2 W3 | 0.92 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 119 | R3 W1 | 0.79 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 146 | R3 W2 | 0.76 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 174 | R3 W3 | 0.80 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 198 | R4 W2 | 0.69 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 210 | R4 W3 | 0.71 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |

## human_on

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 26 | R1 W1 | 0.88 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 44 | R1 W2 | 0.88 | - | 1.00 -> 1.10 | Skill > 0.75 |
| 63 | R2 W1 | 0.85 | - | 1.10 -> 1.20 | Skill > 0.75 |
| 83 | R2 W2 | 0.60 | - | 1.20 -> 1.05 | Damage besar |
| 94 | R2 W3 | 0.74 | - | 1.05 -> 1.05 | Tetap |
| 131 | R3 W1 | 0.64 | - | 1.05 -> 1.05 | Tetap |
| 154 | R3 W2 | 0.68 | - | 1.05 -> 1.05 | Tetap |
| 181 | R3 W3 | 0.68 | - | 1.05 -> 1.05 | Tetap |
| 196 | R3 W3 | 0.46 | - | 1.05 -> 1.05 | Tetap |
| 228 | R4 W3 | 0.74 | - | 1.05 -> 1.05 | Tetap |

## human_s101

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 22 | R1 W1 | 0.98 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 44 | R1 W2 | 0.99 | - | 1.00 -> 1.10 | Skill > 0.75 |
| 59 | R2 W1 | 0.96 | - | 1.10 -> 1.20 | Skill > 0.75 |
| 77 | R2 W2 | 0.86 | - | 1.20 -> 1.20 | Skill > 0.75 (plafon R2 1.20) |
| 93 | R2 W3 | 0.76 | - | 1.20 -> 1.20 | Skill > 0.75 (plafon R2 1.20) |
| 128 | R3 W1 | 0.88 | - | 1.20 -> 1.30 | Skill > 0.75 (plafon R3 1.30) |
| 154 | R3 W2 | 0.70 | - | 1.30 -> 1.30 | Tetap |
| 178 | R3 W3 | 0.58 | - | 1.30 -> 1.30 | Tetap |
| 203 | R3 W4 | 0.67 | - | 1.30 -> 1.30 | Tetap |
| 217 | R4 W2 | 0.67 | - | 1.30 -> 1.15 | HP < 30% (mid-wave) |

## human_s202_off

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 22 | R1 W1 | 0.98 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 40 | R1 W2 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 68 | R2 W2 | 0.85 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 80 | R2 W3 | 0.79 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 101 | R3 W1 | 0.74 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 128 | R3 W2 | 0.75 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 137 | R3 W2 | 0.86 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 152 | R3 W3 | 0.71 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 179 | R4 W2 | 0.77 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |

## novice_off

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 26 | R1 W1 | 0.90 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 41 | R1 W2 | 0.96 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 72 | R2 W1 | 0.87 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 83 | R2 W2 | 0.92 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 95 | R2 W3 | 0.93 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 121 | R3 W1 | 0.75 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 140 | R3 W2 | 0.68 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 150 | R3 W3 | 0.56 | - | 1.00 -> 1.00 | HP < 30% (mid-wave) [DDA OFF] |
| 161 | R3 W3 | 0.72 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |

## novice_on

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 21 | R1 W1 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 42 | R1 W2 | 0.97 | - | 1.00 -> 1.10 | Skill > 0.75 |
| 76 | R2 W1 | 0.95 | - | 1.10 -> 1.20 | Skill > 0.75 |
| 102 | R2 W2 | 0.61 | - | 1.20 -> 1.05 | Damage besar |
| 116 | R2 W3 | 0.48 | - | 1.05 -> 0.90 | HP < 30% (mid-wave) |
| 128 | R2 W3 | 0.52 | - | 0.90 -> 0.75 | HP < 30% |

## novice_s101

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 21 | R1 W1 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) |
| 42 | R1 W2 | 0.98 | - | 1.00 -> 1.10 | Skill > 0.75 |
| 62 | R2 W1 | 0.98 | - | 1.10 -> 1.20 | Skill > 0.75 |
| 85 | R2 W2 | 0.72 | - | 1.20 -> 1.20 | Tetap |
| 112 | R2 W3 | 0.55 | - | 1.20 -> 1.05 | Damage besar |
| 138 | R3 W1 | 0.36 | - | 1.05 -> 0.90 | HP < 30% (mid-wave) |
| 158 | R3 W2 | 0.68 | - | 0.90 -> 0.90 | Tetap |
| 171 | R3 W3 | 0.65 | - | 0.90 -> 0.90 | Tetap |
| 199 | R4 W2 | 0.52 | - | 0.90 -> 0.75 | HP < 30% (mid-wave) |
| 212 | R4 W3 | 0.72 | - | 0.75 -> 0.75 | Tetap |

## novice_s202_off

| t | ruangan-wave | skill | P(struggle) | D | rule |
|---|---|---|---|---|---|
| 20 | R1 W1 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 (tunggu konfirmasi 1/2) [DDA OFF] |
| 38 | R1 W2 | 1.00 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 62 | R2 W1 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 82 | R2 W2 | 0.99 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 105 | R2 W3 | 0.86 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 131 | R3 W1 | 0.88 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 158 | R3 W2 | 0.87 | - | 1.00 -> 1.00 | Skill > 0.75 [DDA OFF] |
| 167 | R3 W2 | 0.71 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 184 | R3 W3 | 0.64 | - | 1.00 -> 1.00 | Tetap [DDA OFF] |
| 203 | R4 W2 | 0.61 | - | 1.00 -> 1.00 | HP < 30% (mid-wave) [DDA OFF] |
| 205 | R4 W2 | 0.50 | - | 1.00 -> 1.00 | HP < 30% [DDA OFF] |
