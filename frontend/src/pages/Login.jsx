import AuthForm from '../components/AuthForm'

export default function Login() {
  return (
    <AuthForm mode="login" title="Log in" action="Log in"
      fields={[
        { name: 'email', label: 'Email', type: 'email', autoComplete: 'email' },
        { name: 'password', label: 'Password', type: 'password', autoComplete: 'current-password' }
      ]}
      footer={{ text: 'New here?', link: 'Create an account', to: '/register' }} />
  )
}
