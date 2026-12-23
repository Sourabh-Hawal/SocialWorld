# Static SocialWorld logo

The user-approved PNG is the artwork source. This component adds no motion, hover effects, filters, recoloring, state, timers or animation dependencies. The logo is static for every motion preference.

```tsx
import { SocialWorldLogo } from "./components/branding";

<SocialWorldLogo size="large" />
<SocialWorldLogo size="small" />
<SocialWorldLogo size="small" showText={false} />
```

Use large on future login/registration/landing screens, small or medium in navigation, and icon-only for collapsed navigation. Parent links/buttons need a 44px touch target. Set alt="" only when nearby accessible text already supplies SocialWorld. Loading screens provide their own status text.

Intrinsic dimensions reserve layout space. Full-logo widths are 96/128/169px, icons 32/48/72px. The supplied source is only 169x111: keep it at or below native size; do not promise sharp large/high-DPI output. No alternate font recreates the embedded wordmark.

The image keeps its original backing on dark surfaces. Existing UI theme tokens are independent of artwork colors. assetBasePath defaults to /branding; configure it if the eventual application is served under a subpath.

There is no React/Vite application or existing login/header/sidebar screen yet. This is reusable source prepared under the approved branding enhancement; application routing, dependency installation and real screen integration remain in their planned modules. The full React build cannot run until that foundation exists.
