# Metal Plate (`metal_plate`)

- **Источник:** Poly Haven — https://polyhaven.com/a/metal_plate
- **Название:** Metal Plate
- **Автор:** Rob Tuytel
- **Лицензия:** CC0 1.0 (public domain) — https://polyhaven.com/license
- **Дата загрузки:** 2026-12-18
- **Набор:** 1k, JPG, 5 карт, 3.18 МБ

## Карты

| Карта | Файл | Размер | Байт | SHA-256 (12) |
|---|---|---|---|---|
| Diffuse | `metal_plate_diff_1k.jpg` | 1024×1024 JPEG | 692234 | `c6b6739eac2c` |
| nor_gl | `metal_plate_nor_gl_1k.jpg` | 1024×1024 JPEG | 770307 | `994f851a84d5` |
| Rough | `metal_plate_rough_1k.jpg` | 1024×1024 JPEG | 775206 | `756308485ce7` |
| AO | `metal_plate_ao_1k.jpg` | 1024×1024 JPEG | 565996 | `715f90d663af` |
| Displacement | `metal_plate_disp_1k.jpg` | 1024×1024 JPEG | 377563 | `8f5fc87e8470` |

## Как использовать

- `nor_gl` — normal map в OpenGL-конвенции (Y+), подходит для Unity/Blender/Godot.
- В Unity импортировать normal map с Texture Type = Normal map; `Rough` — в Smoothness (инверсия).
- Если в проекте появится 3D/URP-материал для башни или панели, эти карты — готовый тайлящийся PBR-сет.
