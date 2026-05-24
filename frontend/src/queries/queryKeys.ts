import type {
	AdminRegistrationsQueryParams,
	EventQueryParams,
	RegistrationsQueryParams
} from '@/types/api'

export const queryKeys = {
	events: (params?: EventQueryParams) => ['events', params] as const,
	event: (id: string) => ['events', id] as const,
	registrations: (ownerKey: string, params?: RegistrationsQueryParams) =>
		['registrations', 'me', ownerKey, params] as const,
	registrationStreak: (ownerKey: string) =>
		['registrations', 'me', ownerKey, 'streak'] as const,
	adminRegistrations: (
		ownerKey: string,
		params?: AdminRegistrationsQueryParams
	) => ['registrations', 'admin', ownerKey, params] as const
}
