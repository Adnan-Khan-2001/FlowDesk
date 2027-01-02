import type { ButtonHTMLAttributes } from 'react'

const styles = {
  primary: 'btn-primary',
  secondary: 'btn-secondary',
  danger: 'bg-red-700 text-white hover:bg-red-800',
}

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: keyof typeof styles
}

export function Button({ variant = 'primary', type = 'button', className = '', ...props }: ButtonProps) {
  return (
    <button
      type={type}
      className={`btn ${styles[variant]} ${className}`}
      {...props}
    />
  )
}
