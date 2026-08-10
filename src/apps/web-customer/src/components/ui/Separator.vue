<script setup lang="ts">
import { computed, type HTMLAttributes } from 'vue'
import { cn } from '@/lib/utils'
const props = defineProps<{ class?: HTMLAttributes['class'] }>()
const classes = computed(() => cn('my-5 h-px w-full border-0 bg-border', props.class))
</script>

<template>
  <hr :class="classes" />
</template>
