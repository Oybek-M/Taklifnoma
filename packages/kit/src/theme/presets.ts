import type { LocalizedText, Theme } from '../schema/index.js'

export interface ThemePreset {
  id: string
  label: LocalizedText
  theme: Theme
}

export const PRESETS: readonly ThemePreset[] = [
  {
    id: 'oltin-islimi',
    label: {
      'uz-Latn': 'Oltin islimi',
      'uz-Cyrl': 'Олтин ислими',
      'ru': 'Золотой ислями',
      'en': 'Golden islimi',
    },
    theme: {
      preset: 'oltin-islimi',
      colors: {
        bg: '#FBF7F0',
        surface: '#FFFFFF',
        text: '#2B2118',
        muted: '#6E5E4C',
        primary: '#8C6A2B',
        onPrimary: '#FFFFFF',
      },
      fonts: { display: 'cormorant-garamond', body: 'montserrat' },
      scale: { type: 'md', space: 'md', radius: 'sm' },
      motion: 'gentle',
      ornament: 'islimi-1',
    },
  },
  {
    id: 'rishton-zangori',
    label: {
      'uz-Latn': 'Rishton zangori',
      'uz-Cyrl': 'Риштон зангори',
      'ru': 'Риштанская лазурь',
      'en': 'Rishton blue',
    },
    theme: {
      preset: 'rishton-zangori',
      colors: {
        bg: '#F6F9FC',
        surface: '#FFFFFF',
        text: '#14263A',
        muted: '#4F6275',
        primary: '#1F5F8B',
        onPrimary: '#FFFFFF',
      },
      fonts: { display: 'lora', body: 'noto-sans' },
      scale: { type: 'md', space: 'md', radius: 'md' },
      motion: 'gentle',
      ornament: 'girih-1',
    },
  },
  {
    id: 'anor',
    label: {
      'uz-Latn': 'Anor',
      'uz-Cyrl': 'Анор',
      'ru': 'Гранат',
      'en': 'Pomegranate',
    },
    theme: {
      preset: 'anor',
      colors: {
        bg: '#FFF8F0',
        surface: '#FFFFFF',
        text: '#2E1A1A',
        muted: '#6B4F4F',
        primary: '#8E1B2C',
        onPrimary: '#FFFFFF',
      },
      fonts: { display: 'eb-garamond', body: 'inter' },
      scale: { type: 'md', space: 'lg', radius: 'md' },
      motion: 'gentle',
      ornament: 'islimi-1',
    },
  },
  {
    id: 'zamonaviy',
    label: {
      'uz-Latn': 'Zamonaviy minimal',
      'uz-Cyrl': 'Замонавий минимал',
      'ru': 'Современный минимализм',
      'en': 'Modern minimal',
    },
    theme: {
      preset: 'zamonaviy',
      colors: {
        bg: '#FFFFFF',
        surface: '#F5F5F2',
        text: '#1F2420',
        muted: '#5C665D',
        primary: '#4F5E44',
        onPrimary: '#FFFFFF',
      },
      fonts: { display: 'noto-serif', body: 'inter' },
      scale: { type: 'md', space: 'lg', radius: 'none' },
      motion: 'off',
    },
  },
]

export function getPreset(id: string): ThemePreset | undefined {
  return PRESETS.find(preset => preset.id === id)
}

/** Returns a deep copy of the preset's theme, or `undefined` for unknown ids. */
export function createThemeFromPreset(id: string): Theme | undefined {
  const preset = getPreset(id)
  return preset ? structuredClone(preset.theme) : undefined
}
