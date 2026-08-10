<script setup lang="ts">
import { computed, type HTMLAttributes } from 'vue'
import { cn } from '@/lib/utils'

const props = defineProps<{ class?: HTMLAttributes['class'] }>()
const classes = computed(() =>
  cn('rounded-2xl border border-border bg-card text-card-foreground shadow-sm', props.class),
)
</script>

<template>
  <section :class="classes"><slot /></section>
</template>
