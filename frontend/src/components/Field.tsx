import type { ComponentProps, ReactNode } from 'react'

type FieldProps = ComponentProps<'input'> & {
  name: string
  label: string
  error?: string
  icon?: ReactNode
  action?: ReactNode
}

export function Field({ label, name, icon, error, action, ...input }: FieldProps) {
  return (
    <div className="min-w-0 flex-1">
      <label className="mb-2.5 block text-sm font-semibold" htmlFor={name}>{label}</label>
      <div className={`field ${error ? 'invalid' : ''}`}>
        {icon}
        <input {...input} id={name} name={name} aria-invalid={!!error}
          aria-describedby={error ? name + '-error' : input['aria-describedby']} />
        {action}
      </div>
      {error && <p className="error mt-2" id={name + '-error'} role="alert">{error}</p>}
    </div>
  )
}
