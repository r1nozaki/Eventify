'use client'

import { useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { apiClient } from '@/lib/api/client'
import { extractApiMessage } from '@/lib/apiError'
import { Button } from '@/components/core/Button/Button'
import type { RegistrationDto } from '@/types/api'

type History = { id: number; previousStatus: number | null; status: number; changedAt: string; isBaseline: boolean }
const labels = ['Очікує', 'Схвалено', 'Відхилено', 'Скасовано']

export function RegistrationActions({ row, manager = false }: { row: RegistrationDto; manager?: boolean }) {
    const client = useQueryClient()
    const [history, setHistory] = useState<History[] | null>(null)
    const [error, setError] = useState('')
    const [busy, setBusy] = useState(false)
    async function act(action: 'history' | 'attendance' | 'cancel') {
        setBusy(true); setError('')
        try {
            if (action === 'history') {
                const response = await apiClient.get<History[]>(`/api/registrations/${row.id}/history`)
                setHistory(response.data)
            } else {
                if (action === 'attendance') await apiClient.post(`/api/registrations/${row.id}/attendance`)
                else await apiClient.delete(`/api/registrations/events/${row.eventId}`)
                await client.invalidateQueries()
            }
        } catch (e) { setError(extractApiMessage(e, 'Не вдалося виконати дію')) }
        finally { setBusy(false) }
    }
    return <div className='space-y-2 text-sm'>
        <div className='flex flex-wrap gap-2'>
            <Button type='button' variant='secondary' disabled={busy} onClick={() => history ? setHistory(null) : act('history')}>Історія</Button>
            {manager && row.status === 'Approved' && !row.checkedInAt && <Button type='button' disabled={busy} onClick={() => act('attendance')}>Відмітити прибуття</Button>}
            {!manager && row.status !== 'Cancelled' && !row.checkedInAt && <Button type='button' variant='secondary' disabled={busy} onClick={() => act('cancel')}>Скасувати участь</Button>}
        </div>
        {row.checkedInAt && <p className='text-green-700'>Прибуття: {new Date(row.checkedInAt).toLocaleString('uk-UA')}</p>}
        {error && <p role='alert' className='text-red-700'>{error}</p>}
        {history && <ol className='space-y-1'>{history.map(h => <li key={h.id}>
            {new Date(h.changedAt).toLocaleString('uk-UA')}: {labels[h.status] ?? h.status}{h.isBaseline ? ' (початковий знімок)' : ''}
        </li>)}</ol>}
    </div>
}
