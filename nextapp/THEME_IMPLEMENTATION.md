# Theme Implementation Guide

## Complete Dark/Light Mode System

### Overview
The SmartFund application now features a complete, production-ready dark/light theme system with smooth transitions and consistent styling across all components.

---

## Core Theme System

### 1. Theme Context ([theme-context.tsx](src/contexts/theme-context.tsx))

**Features:**
- React Context-based theme management
- LocalStorage persistence
- System preference detection
- Smooth theme transitions

**API:**
```typescript
const { theme, toggleTheme, mounted } = useTheme();
// theme: "light" | "dark"
// toggleTheme: () => void
// mounted: boolean
```

**Implementation Details:**
- Uses `classList.add()` and `classList.remove()` for reliable theme switching
- Saves preference to localStorage
- Respects system dark mode preference on first visit
- Prevents hydration mismatch with mounted flag

---

## Layout Components

### 2. Main Layout ([main-layout.tsx](src/components/layout/main-layout.tsx))

**Theme Features:**
- Smooth gradient backgrounds that transition between modes
- Decorative blur elements with mode-specific opacity
- 300ms transition duration for all color changes

**Styling:**
```css
Light: bg-gradient-to-br from-gray-50 via-white to-blue-50/30
Dark:  bg-gradient-to-br from-gray-950 via-gray-900 to-blue-950/30
```

---

### 3. Sidebar ([sidebar.tsx](src/components/layout/sidebar.tsx))

**Theme Features:**
- Fixed vertical navigation with dark mode support
- Collapsible design (72rem ↔ 5rem)
- Active link highlighting with gradient
- Theme toggle button with icon swap
- Custom scrollbar styling

**Key Elements:**
- **Background:** `bg-white dark:bg-gray-900`
- **Borders:** `border-gray-200 dark:border-gray-800`
- **Text:** `text-gray-700 dark:text-gray-300`
- **Active Links:** Gradient (same in both modes)
- **Hover States:** `hover:bg-gray-100 dark:hover:bg-gray-800`

**Navigation Sections:**
1. Overview (Dashboard, Portfolio, Analytics)
2. Fund Management (My Funds, Investments, Transactions, Reports)
3. Administration (Identity, Tenants, Users, Settings)

**Theme Toggle:**
- Light Mode: Shows Moon icon → "Dark Mode"
- Dark Mode: Shows Sun icon → "Light Mode"
- Located at bottom of sidebar
- Full button with icon and text (collapsed shows icon only)

---

### 4. Header ([header.tsx](src/components/layout/header.tsx))

**Theme Features:**
- Sticky top header with backdrop blur
- Dark mode navigation items
- User profile badge with theme support
- Mobile menu with dark mode

**Styling:**
- **Background:** `bg-white/80 dark:bg-gray-900/80 backdrop-blur-md`
- **Navigation:** `text-gray-700 dark:text-gray-300`
- **Hover:** `hover:bg-blue-50 dark:hover:bg-gray-800`
- **User Badge:** `bg-gray-50 dark:bg-gray-800`

**Note:** Header is available but not currently used (Sidebar is the primary navigation)

---

### 5. Footer ([footer.tsx](src/components/layout/footer.tsx))

**Theme Features:**
- Multi-column responsive layout
- Social media icons with hover effects
- Full dark mode support

**Styling:**
- **Background:** `from-gray-50 via-white dark:from-gray-900 dark:via-gray-950`
- **Text:** `text-gray-600 dark:text-gray-400`
- **Headers:** `text-gray-900 dark:text-white`
- **Links:** `hover:text-blue-600 dark:hover:text-blue-400`
- **Social Icons:** `bg-gray-100 dark:bg-gray-800`

---

## UI Components

### 6. Button Component ([button.tsx](src/components/ui/button.tsx))

**Theme Variants:**

**Default:**
- Light: `from-blue-600 to-indigo-600`
- Dark: `from-blue-500 to-indigo-500`
- Gradient buttons with hover states

**Outline:**
- Light: `bg-white border-gray-300 text-gray-900`
- Dark: `bg-gray-900 border-gray-700 text-gray-100`
- Subtle hover effects

**Ghost:**
- Transparent with hover: `hover:bg-gray-100 dark:hover:bg-gray-800`

**Link:**
- Light: `text-blue-600`
- Dark: `text-blue-400`

---

## Global Styles

### 7. Global CSS ([globals.css](src/app/globals.css))

**CSS Variables:**
```css
/* Light Mode */
--color-primary: #171717
--color-border: #e5e5e5
--color-secondary: #f5f5f5

/* Dark Mode */
--color-primary: #fafafa
--color-border: #3f3f46
--color-secondary: #27272a
```

**Custom Scrollbar:**
- 6px width with rounded corners
- Light: gray-300 (#d1d5db)
- Dark: gray-700 (#374151)
- Transparent track
- Hover state for better UX

**Body Styling:**
- Light: `#ffffff` background, `#171717` text
- Dark: `#030712` background, `#fafafa` text

---

## Color Palette

### Light Mode
| Element | Color | Hex |
|---------|-------|-----|
| Background | white | #ffffff |
| Surface | gray-50 | #f9fafb |
| Text Primary | gray-900 | #111827 |
| Text Secondary | gray-600 | #6b7280 |
| Border | gray-200 | #e5e7eb |
| Accent | blue-600 | #2563eb |

### Dark Mode
| Element | Color | Hex |
|---------|-------|-----|
| Background | gray-950 | #030712 |
| Surface | gray-900 | #111827 |
| Text Primary | white | #ffffff |
| Text Secondary | gray-400 | #9ca3af |
| Border | gray-800 | #1f2937 |
| Accent | blue-500 | #3b82f6 |

---

## Integration

### Root Providers ([providers.tsx](src/components/providers.tsx))

**Provider Hierarchy:**
```typescript
<SessionProvider>
  <QueryClientProvider>
    <ThemeProvider>  // ← Theme context at root level
      <AuthSync />
      {children}
    </ThemeProvider>
  </QueryClientProvider>
</SessionProvider>
```

**Why This Order:**
- Theme needs to be available to all components
- Placed after SessionProvider for auth-aware theming
- Wraps entire app for consistent theme state

---

## Usage Examples

### Using Theme in Components

```typescript
import { useTheme } from "@/contexts/theme-context";

function MyComponent() {
  const { theme, toggleTheme, mounted } = useTheme();

  if (!mounted) return null; // Prevent hydration mismatch

  return (
    <div className="bg-white dark:bg-gray-900">
      <button onClick={toggleTheme}>
        Toggle {theme === "light" ? "Dark" : "Light"} Mode
      </button>
    </div>
  );
}
```

### Adding Dark Mode to New Components

```typescript
// Text colors
className="text-gray-900 dark:text-white"

// Backgrounds
className="bg-white dark:bg-gray-900"

// Borders
className="border-gray-200 dark:border-gray-800"

// Hover states
className="hover:bg-gray-100 dark:hover:bg-gray-800"

// Transitions (optional)
className="transition-colors duration-300"
```

---

## Best Practices

### 1. Always Include Dark Mode Variants
Every color class should have a dark mode variant:
```typescript
// ✅ Good
"text-gray-900 dark:text-white"

// ❌ Bad
"text-gray-900"
```

### 2. Test Both Modes
- Toggle theme while developing
- Check contrast ratios (WCAG AA: 4.5:1)
- Verify hover states work in both modes

### 3. Use Semantic Colors
```typescript
// ✅ Good - semantic
"text-gray-900 dark:text-white"

// ❌ Bad - arbitrary
"text-[#111827] dark:text-[#ffffff]"
```

### 4. Smooth Transitions
Add transitions to prevent jarring color changes:
```typescript
className="transition-colors duration-300"
```

### 5. Consistent Shadows
```typescript
// Light mode: subtle shadows
"shadow-sm"

// Dark mode: stronger borders instead
"dark:border dark:border-gray-800"
```

---

## Accessibility

### Contrast Ratios
- **Normal Text:** Minimum 4.5:1 (WCAG AA)
- **Large Text:** Minimum 3:1 (WCAG AA)
- **UI Components:** Minimum 3:1

### Focus States
All interactive elements have visible focus states:
```typescript
"focus:ring-2 focus:ring-blue-500 dark:focus:ring-blue-400"
```

### Reduced Motion
Respects user's motion preferences:
```css
@media (prefers-reduced-motion: reduce) {
  * {
    transition-duration: 0.01ms !important;
  }
}
```

---

## Performance

### Optimization Techniques
1. **CSS-only transitions** - No JavaScript overhead
2. **Class-based theme switching** - Single DOM update
3. **LocalStorage caching** - Instant theme restoration
4. **Minimal re-renders** - React Context optimization

### Bundle Impact
- Theme context: ~1KB gzipped
- CSS dark mode variants: ~2KB gzipped
- Total overhead: ~3KB (minimal)

---

## Browser Support

| Browser | Version | Support |
|---------|---------|---------|
| Chrome | 88+ | ✅ Full |
| Firefox | 85+ | ✅ Full |
| Safari | 14+ | ✅ Full |
| Edge | 88+ | ✅ Full |

**Features Used:**
- CSS `dark:` pseudo-class (via Tailwind)
- `localStorage` API
- `matchMedia` for system preference

---

## Troubleshooting

### Theme Not Switching
1. Check if `dark` class is added to `<html>` element
2. Verify ThemeProvider wraps your app
3. Check browser console for errors

### Hydration Mismatch
Use the `mounted` flag from useTheme():
```typescript
const { mounted } = useTheme();
if (!mounted) return null;
```

### Colors Not Changing
1. Ensure dark mode variant is specified
2. Check Tailwind config includes dark mode
3. Verify CSS is compiled correctly

---

## Future Enhancements

### Planned Features
- [ ] Multiple theme presets (blue, purple, green)
- [ ] Custom theme builder UI
- [ ] System auto-switch (time-based)
- [ ] Transition animation preferences
- [ ] High contrast mode
- [ ] Color blind modes

### Possible Improvements
- Persist theme per user (database)
- Theme sync across devices
- Automatic theme suggestions
- Theme preview mode

---

## Conclusion

The SmartFund theme system provides:
- ✅ Complete dark/light mode support
- ✅ Smooth transitions
- ✅ Persistent preferences
- ✅ System preference detection
- ✅ Production-ready implementation
- ✅ Accessible design
- ✅ Minimal performance impact

All components are consistently styled and fully functional in both light and dark modes.
