import { GoogleLogin } from '@react-oauth/google'
import type { CredentialResponse } from '@react-oauth/google'

interface LoginProps {
  onLogin: (response: CredentialResponse) => void
  error?: string | null
}

export default function Login({ onLogin, error }: LoginProps) {
  return (
    <div className="login-screen">
      <div className="login-card">
        <h1>Team split</h1>
        <p>Accede con tu cuenta de Google</p>
        <GoogleLogin onSuccess={onLogin} />
        {error && <p className="error">{error}</p>}
      </div>
    </div>
  )
}
