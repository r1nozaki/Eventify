'use client'

import { useAuth } from '@/contexts/authContext'
import { fetchMyRegistrationStreak } from '@/lib/api/registrationsApi'
import { isAdminUser } from '@/lib/auth/isAdmin'
import { queryKeys } from '@/queries/queryKeys'
import { useQuery } from '@tanstack/react-query'

export const useRegistrationStreak = () => {
	const { user, isAuthenticated, isHydrated } = useAuth()
	const ownerKey = user?.email.toLowerCase() ?? 'anonymous'
	const enabled = isHydrated && isAuthenticated && !isAdminUser(user?.role)

	return useQuery({
		queryKey: queryKeys.registrationStreak(ownerKey),
		queryFn: fetchMyRegistrationStreak,
		enabled,
		staleTime: 60_000
	})
}
