import { GoogleLogin } from '@react-oauth/google'
import type { CredentialResponse } from '@react-oauth/google'

interface LoginProps {
  onLogin: (response: CredentialResponse) => void
  error?: string | null
  /** Email remembered from the previous session, used as Google's login_hint. */
  emailHint: string | null
  /** Disabled right after an explicit logout so One Tap does not immediately sign back in. */
  autoLogin: boolean
}

export default function Login({ onLogin, error, emailHint, autoLogin }: LoginProps) {
  return (
    <div className="login-screen">
      <div className="login-card">
        <h1>Team split</h1>
        <p>Accede con tu cuenta de Google</p>
        <GoogleLogin
          onSuccess={onLogin}
          useOneTap={autoLogin}
          auto_select={autoLogin}
          context="signin"
          login_hint={emailHint ?? undefined}
        />
        {error && <p className="error">{error}</p>}
      </div>
    </div>
  )
}
