| Scenario | Before ns | After ns | Before/after | Before B/op | After B/op |
|---|---:|---:|---:|---:|---:|
| warm-loop/A=32/E=4096/P=1/composite=False | 8148.6 | 5807.2 | 1.40 | 32.0 | 32.0 |
| warm-loop/A=32/E=4096/P=8/composite=False | 8033.0 | 5664.7 | 1.42 | 32.0 | 32.0 |
| warm-direct/A=32/E=4096/composite=False | 2909.3 | 2812.2 | 1.03 | 0.0 | 0.0 |
| warm-loop/A=32/E=4096/P=128/composite=False | 8750.4 | 6493.1 | 1.35 | 32.0 | 32.0 |
| warm-loop/A=32/E=4096/P=1/composite=True | 27971.1 | 27710.1 | 1.01 | 32.0 | 32.0 |
| warm-loop/A=32/E=4096/P=8/composite=True | 27952.2 | 28044.5 | 1.00 | 32.0 | 32.0 |
| warm-direct/A=32/E=4096/composite=True | 3485.1 | 3479.1 | 1.00 | 0.0 | 0.0 |
| warm-loop/A=32/E=4096/P=128/composite=True | 28482.7 | 28472.1 | 1.00 | 32.0 | 32.0 |
