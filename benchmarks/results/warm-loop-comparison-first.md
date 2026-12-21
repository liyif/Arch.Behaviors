| Scenario | Before ns | After ns | Before/after | Before B/op | After B/op |
|---|---:|---:|---:|---:|---:|
| warm-loop/A=32/E=4096/P=1/composite=False | 8195.7 | 5671.4 | 1.45 | 32.0 | 32.0 |
| warm-loop/A=32/E=4096/P=8/composite=False | 8342.0 | 5705.2 | 1.46 | 32.0 | 32.0 |
| warm-direct/A=32/E=4096/composite=False | 2864.6 | 2887.6 | 0.99 | 0.0 | 0.0 |
| warm-loop/A=32/E=4096/P=128/composite=False | 8887.8 | 6477.8 | 1.37 | 32.0 | 32.0 |
| warm-loop/A=32/E=4096/P=1/composite=True | 27835.2 | 28608.5 | 0.97 | 32.0 | 32.0 |
| warm-loop/A=32/E=4096/P=8/composite=True | 27888.4 | 27375.3 | 1.02 | 32.0 | 32.0 |
| warm-direct/A=32/E=4096/composite=True | 3457.2 | 3467.7 | 1.00 | 0.0 | 0.0 |
| warm-loop/A=32/E=4096/P=128/composite=True | 29168.8 | 28049.2 | 1.04 | 32.0 | 32.0 |
