'use client'

import { useAuth } from '@/contexts/authContext'
import { createRegistration } from '@/lib/api/registrationsApi'
import { queryKeys } from '@/queries/queryKeys'
import type { RegistrationDto } from '@/types/api'
import { useMutation, useQueryClient } from '@tanstack/react-query'

export const useCreateRegistration = () => {
	const qc = useQueryClient()
	const { user } = useAuth()
	const ownerKey = user?.email.toLowerCase() ?? 'anonymous'

	return useMutation({
		mutationFn: async (eventId: string) => await createRegistration(eventId),
		onSuccess: (created: RegistrationDto) => {
			qc.invalidateQueries({ queryKey: ['registrations', 'me'] })
			qc.invalidateQueries({ queryKey: queryKeys.registrationStreak(ownerKey) })
			qc.invalidateQueries({
				queryKey: queryKeys.event(created.eventId)
			})
			qc.invalidateQueries({ queryKey: ['events'] })
		}
	})
}
