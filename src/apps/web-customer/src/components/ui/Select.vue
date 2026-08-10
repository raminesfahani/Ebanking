<script setup lang="ts">
import { computed, type HTMLAttributes } from 'vue'
import { cn } from '@/lib/utils'

type Option = string | { label: string; value: string }

const props = withDefaults(
  defineProps<{
    modelValue?: string | number
    options?: Option[]
    class?: HTMLAttributes['class']
    disabled?: boolean
  }>(),
  { options: () => [] },
)
const emit = defineEmits<{ 'update:modelValue': [value: string] }>()
const classes = computed(() =>
  cn(
    'flex h-10 w-full rounded-lg border border-input bg-card px-3 py-2 text-sm shadow-xs focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring disabled:cursor-not-allowed disabled:opacity-50',
    props.class,
  ),
)
</script>

<template>
  <select
    :class="classes"
    :value="modelValue"
    :disabled="disabled"
    @change="emit('update:modelValue', ($event.target as HTMLSelectElement).value)"
  >
    <option v-for="(o, i) in options" :key="i" :value="typeof o === 'string' ? o : o.value">
      {{ typeof o === 'string' ? o : o.label }}
    </option>
  </select>
</template>
