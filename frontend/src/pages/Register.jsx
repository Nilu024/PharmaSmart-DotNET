import AuthForm from '../components/AuthForm'

export default function Register() {
  return (
    <AuthForm mode="register" title="Create an account" action="Create account"
      fields={[
        { name: 'fullName', label: 'Full name', autoComplete: 'name', maxLength: 100 },
        { name: 'email', label: 'Email', type: 'email', autoComplete: 'email' },
        { name: 'password', label: 'Password (8 or more characters)', type: 'password', minLength: 8, autoComplete: 'new-password' }
      ]}
      footer={{ text: 'Already registered?', link: 'Log in', to: '/login' }} />
  )
}
