'use client'

import { useQuery } from '@tanstack/react-query'
import { apiClient } from '@/lib/api/client'
import type { UseFormReturn } from 'react-hook-form'
import type { CreateEventFormValues } from '@/features/events/schemas/createEventForm'

export function VenueFields({ form }: { form: UseFormReturn<CreateEventFormValues> }) {
    const venues = useQuery({ queryKey: ['venues'], queryFn: async () => (await apiClient.get<{id: string; name: string; city: string}[]>('/api/venues')).data })
    return <div className='space-y-3'>
        <label className='block text-sm'>Майданчик
            <select className='mt-1 w-full rounded-lg border p-2' {...form.register('venueId')}>
                <option value=''>Без прив’язки до майданчика</option>
                {venues.data?.map(v => <option key={v.id} value={v.id}>{v.name} — {v.city}</option>)}
            </select>
        </label>
        <label className='block text-sm'>Посилання на онлайн-зустріч
            <input type='url' placeholder='https://' className='mt-1 w-full rounded-lg border p-2' {...form.register('meetingUrl')} />
        </label>
        {form.formState.errors.meetingUrl && <p className='text-red-700'>{form.formState.errors.meetingUrl.message}</p>}
    </div>
}
