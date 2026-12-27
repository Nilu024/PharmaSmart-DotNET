import { createContext, useContext, useEffect, useState } from 'react'
import { api, TOKEN_KEY } from '../api/client'

const AuthContext = createContext(null)
export const useAuth = () => useContext(AuthContext)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [loading, setLoading] = useState(() => !!localStorage.getItem(TOKEN_KEY))

  // Restore the session after a page refresh
  useEffect(() => {
    if (!localStorage.getItem(TOKEN_KEY)) return
    api('/auth/me')
      .then(setUser)
      .catch((e) => e.status === 401 && localStorage.removeItem(TOKEN_KEY))
      .finally(() => setLoading(false))
  }, [])

  // path is 'login' or 'register'
  const signIn = async (path, body) => {
    const data = await api(`/auth/${path}`, { method: 'POST', body })
    localStorage.setItem(TOKEN_KEY, data.token)
    setUser(data.user)
  }

  const logout = () => {
    localStorage.removeItem(TOKEN_KEY)
    setUser(null)
  }

  return (
    <AuthContext.Provider value={{ user, loading, signIn, logout }}>
      {children}
    </AuthContext.Provider>
  )
}
