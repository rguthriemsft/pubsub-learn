---
name: "fluent-ui-theming"
description: "Fluent UI v9 design token system for consistent, accessible theming without hardcoded CSS colors"
domain: "frontend"
confidence: "high"
source: "earned"
---

## Context

The portal uses Fluent UI v9 design tokens for all styling. This ensures:
- Consistent colors, spacing, typography across the app
- Automatic accessibility (contrast ratios, focus indicators)
- Theme-aware styling (light/dark mode support)
- Constitution §6.6 compliance (no hardcoded CSS colors)

This skill documents the token system and usage patterns.

## Patterns

### Design Token System

Fluent UI provides semantic tokens for every visual property:

**Colors**:
- `tokens.colorBrandBackground` — Brand color for headers, accents
- `tokens.colorNeutralBackground2` — Secondary background (main content area)
- `tokens.colorNeutralForeground3` — Tertiary text (labels, subtle text)
- `tokens.colorPaletteGreenForeground1` — Success/completed states
- `tokens.colorPaletteRedForeground1` — Error/failed states

**Spacing**:
- `tokens.spacingHorizontalM`, `tokens.spacingHorizontalL` — Horizontal padding/margin
- `tokens.spacingVerticalS`, `tokens.spacingVerticalM` — Vertical padding/margin

**Typography**:
- `tokens.fontSizeBase200`, `tokens.fontSizeBase400` — Font sizes
- `tokens.fontWeightSemibold` — Font weights
- `tokens.fontFamilyMonospace` — Monospace font for code/IDs

**Layout**:
- `tokens.borderRadiusMedium` — Border radius for cards
- `tokens.strokeWidthThin` — Border width

### makeStyles Hook

All styling uses `makeStyles` hook with token references:

```typescript
import { makeStyles, tokens, shorthands } from '@fluentui/react-components';

const useStyles = makeStyles({
  container: {
    backgroundColor: tokens.colorNeutralBackground2,
    ...shorthands.padding(tokens.spacingVerticalM, tokens.spacingHorizontalL),
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
  },
  title: {
    color: tokens.colorBrandForeground1,
    fontSize: tokens.fontSizeBase400,
    fontWeight: tokens.fontWeightSemibold,
  },
});

function MyComponent() {
  const styles = useStyles();
  return <div className={styles.container}>...</div>;
}
```

### Shorthands for Common Properties

Fluent UI provides `shorthands` for properties with multiple values:

```typescript
import { shorthands } from '@fluentui/react-components';

// Padding (4-value shorthand)
...shorthands.padding(tokens.spacingVerticalS, tokens.spacingHorizontalM)
// Expands to: paddingTop, paddingRight, paddingBottom, paddingLeft

// Margin
...shorthands.margin(tokens.spacingVerticalM, '0')

// Gap (for flexbox)
...shorthands.gap(tokens.spacingVerticalS)

// Border radius
...shorthands.borderRadius(tokens.borderRadiusMedium)
```

### Semantic Color Tokens by Use Case

**Backgrounds**:
- `colorNeutralBackground1` — Primary background (white/off-white)
- `colorNeutralBackground2` — Secondary background (light gray)
- `colorBrandBackground` — Brand-colored backgrounds (blue)
- `colorPaletteGreenBackground1` — Success backgrounds
- `colorPaletteRedBackground1` — Error backgrounds

**Foregrounds (Text)**:
- `colorNeutralForeground1` — Primary text (black/dark)
- `colorNeutralForeground3` — Tertiary text (gray labels)
- `colorNeutralForegroundOnBrand` — Text on brand backgrounds (white)
- `colorPaletteGreenForeground1` — Success text
- `colorPaletteRedForeground1` — Error text

**Interactive States**:
- `colorBrandForeground1` — Brand-colored interactive elements
- `colorNeutralForeground2BrandSelected` — Selected state text

### FluentProvider Theme Integration

Root component wraps app in `FluentProvider` with theme:

```typescript
import { FluentProvider, webLightTheme } from '@fluentui/react-components';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <FluentProvider theme={webLightTheme}>
      <App />
    </FluentProvider>
  </StrictMode>,
);
```

Available themes:
- `webLightTheme` — Light mode (default)
- `webDarkTheme` — Dark mode
- `teamsLightTheme`, `teamsDarkTheme` — Microsoft Teams themes

### No Hardcoded Colors

**Constitution §6.6 Compliance**: Portal contains ZERO hardcoded CSS colors.

```typescript
// ❌ WRONG — Hardcoded color
const useStyles = makeStyles({
  error: {
    backgroundColor: '#fee',  // Violates §6.6
    color: '#c00',
  },
});

// ✅ CORRECT — Token-based
const useStyles = makeStyles({
  error: {
    backgroundColor: tokens.colorPaletteRedBackground1,
    color: tokens.colorPaletteRedForeground1,
  },
});
```

### Icon Colors via Tokens

Icons use token-based colors for consistency:

```typescript
const useStyles = makeStyles({
  iconCompleted: {
    color: tokens.colorPaletteGreenForeground1,
  },
  iconFailed: {
    color: tokens.colorPaletteRedForeground1,
  },
  iconProcessing: {
    color: tokens.colorBrandForeground1,
  },
  iconDefault: {
    color: tokens.colorNeutralForeground3,
  },
});

<CheckmarkCircle24Filled className={styles.iconCompleted} />
```

## Examples

### Header Component

```typescript
import { makeStyles, tokens, shorthands, Text } from '@fluentui/react-components';

const useStyles = makeStyles({
  header: {
    height: '48px',
    backgroundColor: tokens.colorBrandBackground,
    display: 'flex',
    alignItems: 'center',
    ...shorthands.padding('0', tokens.spacingHorizontalL),
    ...shorthands.gap(tokens.spacingHorizontalM),
    flexShrink: 0,
  },
  title: {
    color: tokens.colorNeutralForegroundOnBrand,
    fontWeight: tokens.fontWeightSemibold,
    fontSize: tokens.fontSizeBase400,
  },
});

export function Header() {
  const styles = useStyles();
  return (
    <header className={styles.header}>
      <Text className={styles.title}>Portal Job System</Text>
    </header>
  );
}
```

### Job Status Card with Semantic Colors

```typescript
const useStyles = makeStyles({
  errorDetail: {
    backgroundColor: tokens.colorPaletteRedBackground1,
    ...shorthands.padding(tokens.spacingVerticalS, tokens.spacingHorizontalM),
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    color: tokens.colorPaletteRedForeground1,
    fontSize: tokens.fontSizeBase200,
  },
  resultDetail: {
    backgroundColor: tokens.colorPaletteGreenBackground1,
    ...shorthands.padding(tokens.spacingVerticalS, tokens.spacingHorizontalM),
    ...shorthands.borderRadius(tokens.borderRadiusMedium),
    color: tokens.colorPaletteGreenForeground1,
    fontSize: tokens.fontSizeBase200,
  },
});

// Usage in component
{status.error && (
  <div className={styles.errorDetail}>
    <Text weight="semibold">Error: </Text>
    <Text>{status.error}</Text>
  </div>
)}

{status.result && (
  <div className={styles.resultDetail}>
    <Text weight="semibold">Result: </Text>
    <Text>{status.result}</Text>
  </div>
)}
```

### Minimal Reset CSS

Portal uses minimal CSS reset — all other styling via tokens:

```css
/* index.css — ONLY reset, no colors */
*,
*::before,
*::after {
  box-sizing: border-box;
}

html,
body {
  margin: 0;
  padding: 0;
  height: 100%;
}

#root {
  height: 100%;
}
```

## Anti-Patterns

- **Don't use hardcoded colors** — Always use tokens for colors, even for quick prototypes
- **Don't use raw CSS values** — Use token spacing values, not `10px` or `1rem`
- **Don't bypass makeStyles** — Inline styles lose token reactivity and theme support
- **Don't use `style` prop for colors** — Use makeStyles + className pattern
- **Don't mix token systems** — Don't combine Fluent tokens with other design systems

## Gotchas

- **Token imports**: Must import `tokens` from `@fluentui/react-components`, not `@fluentui/react`
- **Shorthands destructuring**: Use spread operator `...shorthands.padding()` not direct assignment
- **Theme context**: Components must be inside `<FluentProvider>` to access tokens
- **Type checking**: TypeScript ensures token names are correct; typos fail at compile time
- **Dark mode**: Tokens auto-adapt if theme switches to `webDarkTheme` — no code changes needed

## References

- Portal styling examples: All files in `portal/src/components/` and `portal/src/pages/`
- Token usage: `portal/src/App.tsx`, `portal/src/components/Header.tsx`, `portal/src/components/JobStatusCard.tsx`
- Theme setup: `portal/src/main.tsx`
- Constitution: §6.6 (No hardcoded CSS colors)
- Fluent UI docs: https://react.fluentui.dev/?path=/docs/theme-colors--docs
- Token reference: https://react.fluentui.dev/?path=/docs/theme-design-tokens--docs
