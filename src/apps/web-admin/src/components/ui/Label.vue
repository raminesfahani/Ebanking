<script setup lang="ts">
import { computed, type HTMLAttributes } from 'vue'
import { cn } from '@/lib/utils'

const props = defineProps<{ class?: HTMLAttributes['class']; for?: string }>()
const classes = computed(() => cn('mb-2 mt-4 block text-xs font-semibold tracking-wide text-muted-foreground', props.class))
</script>

<template>
  <label :for="props.for" :class="classes"><slot /></label>
</template>
