// Shared management navigation; actual event ownership is enforced by the API.
export const isAdminUser = (role: string | undefined): boolean =>
	role === 'Admin' || role === 'Organizer'
