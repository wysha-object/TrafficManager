import { defineConfig } from 'eslint/config'
import react from 'eslint-plugin-react'
import perfectionist from 'eslint-plugin-perfectionist'
import typescriptEslintParser from '@typescript-eslint/parser'
import typescriptEslint from 'typescript-eslint'

export default defineConfig([
  {
    files: ['**/*.{js,jsx,ts,tsx}'],
    languageOptions: {
      parser: typescriptEslintParser,
      parserOptions: {
        ecmaFeatures: {
          jsx: true,
        },
      },
    },
    plugins: {
      '@typescript-eslint': typescriptEslint.plugin,
      perfectionist,
      react,
    },
    rules: {
      'perfectionist/sort-objects': ['warn', { partitionByComputedKey: true }],
      'react/jsx-sort-props': ['warn'],
    },
  },
  {
    files: ['**/*.{jsx,tsx}'],
    rules: {
      'perfectionist/sort-objects': [
        'warn',
        {
          customGroups: [
            {
              elementNamePattern: '^inset((Block|Inline)(Start|End)?)?$',
              groupName: 'inset',
            },
            {
              elementNamePattern: '^(top|right|bottom|left)$',
              groupName: 'offsets',
            },
            {
              elementNamePattern:
                '^(display|visibility|overflow|overflowX|overflowY|boxSizing)$',
              groupName: 'display',
            },
            {
              elementNamePattern:
                '^(flex([A-Z].*)?|grid([A-Z].*)?|align[A-Z].*|justify[A-Z].*|place[A-Z].*|gap|rowGap|columnGap|order)$',
              groupName: 'layout',
            },
            {
              elementNamePattern:
                '^(width|height|minWidth|minHeight|maxWidth|maxHeight|aspectRatio)$',
              groupName: 'size',
            },
            {
              elementNamePattern:
                '^(margin|padding)(Top|Right|Bottom|Left|Block(Start|End)?|Inline(Start|End)?)?$',
              groupName: 'spacing',
            },
            {
              elementNamePattern:
                '^(color|font([A-Z].*)?|lineHeight|letterSpacing|text[A-Z].*|whiteSpace)$',
              groupName: 'typography',
            },
            {
              elementNamePattern: '^border(Bottom|Left|Right|Top)Color$',
              groupName: 'borderSideColors',
            },
            {
              elementNamePattern:
                '^(background([A-Z].*)?|border([A-Z].*)?|boxShadow|fill|stroke([A-Z].*)?)$',
              groupName: 'appearance',
            },
            {
              elementNamePattern:
                '^(opacity|filter|mask([A-Z].*)?|transform([A-Z].*)?)$',
              groupName: 'effects',
            },
          ],
          groups: [
            'inset',
            'offsets',
            'display',
            'layout',
            'size',
            'spacing',
            'typography',
            'appearance',
            'borderSideColors',
            'effects',
            'unknown',
          ],
          partitionByComputedKey: true,
          useConfigurationIf: {
            matchesAstSelector:
              'JSXAttribute[name.name="style"] > JSXExpressionContainer > ObjectExpression',
          },
        },
        { partitionByComputedKey: true },
      ],
    },
  },
])
