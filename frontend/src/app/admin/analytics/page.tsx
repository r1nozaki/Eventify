'use client'

import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiClient } from '@/lib/api/client'
import { extractApiMessage } from '@/lib/apiError'
import { Button } from '@/components/core/Button/Button'
import { useAuth } from '@/contexts/authContext'

type Metrics = { event_id: string; title: string; category: string; registrations: number; approved: number; attendance: number; capacity: number; occupancy_percent: number; attendance_percent: number | null; observed_at: string }

export default function AnalyticsPage() {
    const auth = useAuth()
    const client = useQueryClient()
    const query = useQuery({ queryKey: ['warehouse', auth.user?.email], queryFn: async () => (await apiClient.get<Metrics[]>('/api/analytics/events')).data })
    const refresh = useMutation({ mutationFn: () => apiClient.post('/api/analytics/refresh'), onSuccess: () => client.invalidateQueries({ queryKey: ['warehouse'] }) })
    return <main className='mx-auto max-w-6xl space-y-6 px-4 py-10'>
        <h1 className='text-3xl font-bold'>Аналітика заходів</h1>
        <p>Дані останнього завантаження сховища. Заповнюваність враховує схвалені заявки; відвідуваність — зафіксовані прибуття.</p>
        {auth.user?.role === 'Admin' && <Button disabled={refresh.isPending} onClick={() => refresh.mutate()}>{refresh.isPending ? 'Оновлення…' : 'Оновити дані'}</Button>}
        {(query.error || refresh.error) && <p role='alert' className='text-red-700'>{extractApiMessage(query.error || refresh.error, 'Не вдалося отримати аналітику')}</p>}
        {query.isLoading && <p>Завантаження…</p>}
        {query.data?.length === 0 && <p>У сховищі ще немає заходів. Запустіть оновлення даних.</p>}
        <div className='overflow-x-auto'><table className='w-full text-left text-sm'>
            <thead><tr>{['Захід', 'Реєстрації', 'Схвалено', 'Відвідали', 'Місткість', 'Заповнюваність', 'Відвідуваність', 'Станом на'].map(x => <th className='p-3' key={x}>{x}</th>)}</tr></thead>
            <tbody>{query.data?.map(x => <tr key={x.event_id} className='border-t'>
                <td className='p-3'>{x.title}</td><td className='p-3'>{x.registrations}</td><td className='p-3'>{x.approved}</td><td className='p-3'>{x.attendance}</td><td className='p-3'>{x.capacity}</td>
                <td className='p-3'>{x.occupancy_percent}%</td><td className='p-3'>{x.attendance_percent == null ? 'Немає даних' : `${x.attendance_percent}%`}</td><td className='p-3'>{new Date(x.observed_at).toLocaleString('uk-UA')}</td>
            </tr>)}</tbody>
        </table></div>
        <p className='text-sm text-gray-600'>Відвідуваність доступна після початку заходу, коли відомий стан реєстрацій на момент початку. Реєстрації включають скасовані заявки; повторна заявка тієї самої особи не збільшує цю кількість.</p>
    </main>
}
