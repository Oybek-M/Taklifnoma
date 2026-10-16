<script setup lang="ts">
withDefaults(defineProps<{
  title?: string
  names?: string
  date?: string
  venue?: string
  bg?: string
  primary?: string
  text?: string
  muted?: string
  ornamentSvg?: string
}>(), {
  title: 'Taklifnoma',
  names: '',
  date: '',
  venue: '',
  bg: '#FDFBF7',
  primary: '#8B2635',
  text: '#1C1917',
  muted: '#78716C',
  ornamentSvg: '',
})
</script>

<template>
  <div
    :style="{
      width: '1200px',
      height: '630px',
      display: 'flex',
      flexDirection: 'column',
      alignItems: 'center',
      justifyContent: 'center',
      backgroundColor: bg,
      color: text,
      fontFamily: 'serif',
      padding: '60px 80px',
      boxSizing: 'border-box',
      textAlign: 'center',
      border: `16px solid ${primary}`,
      position: 'relative',
    }"
  >
    <!-- Top inner frame -->
    <div
      :style="{
        position: 'absolute',
        top: '24px',
        left: '24px',
        right: '24px',
        bottom: '24px',
        border: `2px solid ${muted}33`,
        pointerEvents: 'none',
      }"
    />

    <!-- Event Title (small caps / subtitle) -->
    <div
      v-if="title"
      :style="{
        fontSize: '28px',
        fontWeight: '500',
        color: primary,
        letterSpacing: '4px',
        textTransform: 'uppercase',
        marginBottom: '20px',
      }"
    >
      {{ title }}
    </div>

    <!-- Main Names -->
    <div
      v-if="names"
      :style="{
        fontSize: '64px',
        fontWeight: 'bold',
        color: text,
        lineHeight: '1.2',
        marginBottom: '24px',
        maxWidth: '1000px',
      }"
    >
      {{ names }}
    </div>

    <!-- Ornament Divider -->
    <div
      v-if="ornamentSvg"
      :style="{
        color: primary,
        width: '280px',
        height: '36px',
        marginBottom: '28px',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
      }"
      v-html="ornamentSvg"
    />

    <!-- Date -->
    <div
      v-if="date"
      :style="{
        fontSize: '32px',
        fontWeight: '600',
        color: text,
        marginBottom: '12px',
      }"
    >
      {{ date }}
    </div>

    <!-- Venue -->
    <div
      v-if="venue"
      :style="{
        fontSize: '24px',
        color: muted,
        maxWidth: '800px',
      }"
    >
      {{ venue }}
    </div>
  </div>
</template>
