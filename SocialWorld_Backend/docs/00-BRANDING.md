# SocialWorld approved static branding

Updated 16 October 2026, Asia/Calcutta. The user's supplied blue/cyan/orange 3D-style S with navy Social and bright-blue World supersedes the Phase 1 S/orbit concept. The latest instruction requires a static logo everywhere and cancels the earlier animation request.

## Approved source and preservation

The [original PNG](../../SocialWorld_Frontend/public/branding/socialworld-approved-logo.png) is saved byte-for-byte from the supplied image: 169x111 pixels, 23,238 bytes. SHA-256: fcfaf9dcc11e4076a8c7fadf76e8eac93b1e9d2f606abc6e2a5d7033f8be1762. [Asset metadata](../../SocialWorld_Frontend/public/branding/approved-logo.json) records dimensions, hash and icon viewport.

The symbol, gradients, wordmark typography, spacing and background are the original pixels. No tracing, redesign, font substitution, recoloring, inversion, background removal, AI regeneration or upscale is applied. Exact gradient colors come from the image; an invented single HEX value is not a replacement for the approved artwork.

## Current assets

| File | Use |
|---|---|
| [socialworld-approved-logo.png](../../SocialWorld_Frontend/public/branding/socialworld-approved-logo.png) | Original full logo; default component image |
| [socialworld-logo.svg](../../SocialWorld_Frontend/public/branding/socialworld-logo.svg) | Full-logo compatibility wrapper containing original PNG |
| [socialworld-logo-light.svg](../../SocialWorld_Frontend/public/branding/socialworld-logo-light.svg) | Same unchanged full artwork for compatibility |
| [socialworld-logo-dark.svg](../../SocialWorld_Frontend/public/branding/socialworld-logo-dark.svg) | Same unchanged full artwork for compatibility |
| [socialworld-icon.svg](../../SocialWorld_Frontend/public/branding/socialworld-icon.svg) | Static S-only viewport of original image |
| [socialworld-favicon.svg](../../SocialWorld_Frontend/public/branding/socialworld-favicon.svg) | Static favicon using the same approved S viewport |
| [legacy-phase1](../../SocialWorld_Frontend/public/branding/legacy-phase1/) | Preserved historical S/orbit SVGs; no active application use |

These SVG files are wrappers around embedded raster bytes, not editable vector reconstructions. Full-logo variants are intentionally identical; there is no recolored dark version. The icon viewBox is 42 0 84 82: it retains the S (observed colored bounds x47-119/y7-78) and excludes the wordmark beginning at y83.

## Static behavior, components and placements

[SocialWorldLogo.tsx](../../SocialWorld_Frontend/src/components/branding/SocialWorldLogo.tsx) and its [CSS Module](../../SocialWorld_Frontend/src/components/branding/SocialWorldLogo.module.css) expose size, showText, alt, className and assetBasePath. No animation mode prop, reveal, ribbon highlight, particle, glow, floating, hover transform, timer, hook or animation library is included. The same static pixels remain visible for every motion preference.

Full-logo widths are small 96, medium 128 and large 169 CSS pixels; icon widths are 32/48/72. Intrinsic image width/height reserve layout space and proportional CSS prevents distortion. The 169x111 source limits large/high-DPI sharpness; use the supplied source within native bounds rather than claiming a high-resolution replacement.

| Area | Behavior / integration status |
|---|---|
| Existing branding specimen | Updated to the approved static source, both themes and compact sizes |
| README/documentation | Static approved logo |
| Login/registration/landing/loading | Future screen modules use full static component; screens do not yet exist |
| Header/sidebar/mobile/collapsed navigation | Future components use small/full or icon-only static mode |
| Favicon | Approved static S; active in existing specimen |

## Themes, colors and typography

The logo retains its original light backing on light and dark surfaces. Use --sw-logo-surface: #FFFFFF around the image; never recolor the navy wordmark for dark mode. The wordmark's embedded typography is authoritative, rather than recreating it using Inter or system text.

The existing application UI tokens remain independent of logo pixels: light canvas #F6F7FB, text #172033, primary #4338CA, secondary #0F766E; dark canvas #0E1423, text #F6F7FB, primary #A5B4FC, secondary #5EEAD4. This enhancement does not redesign the UI. The token source is [tokens.css](../../SocialWorld_Frontend/public/branding/tokens.css).

Inter remains an optional future interface font under SIL OFL 1.1; it is not the logo font. No font or animation dependency was added. Interface spacing stays on the 4px scale; control corners 12px, card corners 16px.

## Accessibility and usage

Use alt="SocialWorld" for an independent brand image. Use empty alt only when adjacent accessible text supplies the name. Linked 32px icons need a parent hit target at least 44px. A static logo is not a loading status; the parent provides progress text. Keep aspect ratio, original artwork and visible breathing room. Do not stretch, recolor, rotate, filter, mask or animate any part.

The [static preview](../../SocialWorld_Frontend/design/brand-preview.html) demonstrates themes and sizes. Browser/asset checks and unavailable application build checks are recorded in [verification](26-TEST-EXECUTION-REPORT.md).
