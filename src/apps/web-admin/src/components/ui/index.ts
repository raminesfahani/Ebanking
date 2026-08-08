import { defineComponent, h, type PropType } from 'vue'
import { cn } from '@/lib/utils'
const element = (tag: string, base: string) => defineComponent({ inheritAttrs: false, props: { class: String }, setup(props, { slots, attrs }) { return () => h(tag, { ...attrs, class: cn(base, props.class) }, slots.default?.()) } })
export const Button = element('button', 'btn')
export const Input = element('input', 'input')
export const Label = element('label', 'label')
export const Card = element('section', 'card')
export const Badge = element('span', 'badge')
export const Table = element('table', 'table')
export const Textarea = element('textarea', 'input textarea')
export const Separator = element('hr', 'separator')
export const Select = defineComponent({ inheritAttrs: false, props: { modelValue: [String, Number] as PropType<string | number>, options: { type: Array as PropType<string[]>, default: () => [] }, class: String }, emits: ['update:modelValue'], setup(props, { attrs, emit }) { return () => h('select', { ...attrs, class: cn('input', props.class), value: props.modelValue, onChange: (e: Event) => emit('update:modelValue', (e.target as HTMLSelectElement).value) }, props.options.map((o) => h('option', { value: o }, o))) } })
