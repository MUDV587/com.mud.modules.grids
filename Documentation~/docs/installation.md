# Installation

## Package Manager (Git URL)

1. Open **Window > Package Manager**.
2. Click **+**.
3. Select **Add package from git URL...**.
4. Enter:

```text
https://github.com/MUDV587/com.mud.modules.grids.git#v0.1.0
```

## manifest.json

Add to `Packages/manifest.json`:

```json
"com.mud.modules.grids": "https://github.com/MUDV587/com.mud.modules.grids.git#v0.1.0"
```

## Requirements

- Unity 2022.3 LTS or newer
- Universal Render Pipeline (`com.unity.render-pipelines.universal` 14.0.0+)
