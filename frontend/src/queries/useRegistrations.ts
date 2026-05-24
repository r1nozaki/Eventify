'use client'

import { useAuth } from '@/contexts/authContext'
import { fetchMyRegistrations } from '@/lib/api/registrationsApi'
import { isAdminUser } from '@/lib/auth/isAdmin'
import { queryKeys } from '@/queries/queryKeys'
import type { RegistrationsQueryParams } from '@/types/api'
import { useQuery } from '@tanstack/react-query'

export const useRegistrations = (params?: RegistrationsQueryParams) => {
	const { user, isAuthenticated, isHydrated } = useAuth()
	const ownerKey = user?.email.toLowerCase() ?? 'anonymous'
	const enabled = isHydrated && isAuthenticated && !isAdminUser(user?.role)

	return useQuery({
		queryKey: queryKeys.registrations(ownerKey, params),
		queryFn: async () => await fetchMyRegistrations(params),
		enabled
	})
}
