'use client'
import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiClient } from '@/lib/api/client'
import { extractApiMessage } from '@/lib/apiError'
import { Button } from '@/components/core/Button/Button'

export default function VenuesPage() {
    const client = useQueryClient()
    const [name, setName] = useState('')
    const [address, setAddress] = useState('')
    const [city, setCity] = useState('')
    const query = useQuery({queryKey:['venues'],queryFn:async() => (await apiClient.get<{id:string;name:string;address:string;city:string}[]>('/api/venues')).data})
    const save = useMutation({mutationFn:() => apiClient.post('/api/venues',{name,address,city}),onSuccess:async() => {
        setName('');setAddress('');setCity('');await client.invalidateQueries({queryKey:['venues']})
    }})
    return <main className='mx-auto max-w-3xl space-y-6 px-4 py-10'>
        <h1 className='text-3xl font-bold'>Майданчики</h1>
        <form className='space-y-3' onSubmit={e => {e.preventDefault();save.mutate()}}>
            <label className='block'>Назва<input required maxLength={300} className='block w-full rounded border p-2' value={name} onChange={e=>setName(e.target.value)}/></label>
            <label className='block'>Місто<input required maxLength={100} className='block w-full rounded border p-2' value={city} onChange={e=>setCity(e.target.value)}/></label>
            <label className='block'>Адреса<input required maxLength={500} className='block w-full rounded border p-2' value={address} onChange={e=>setAddress(e.target.value)}/></label>
            <Button type='submit' disabled={save.isPending}>Додати майданчик</Button>
        </form>
        {(save.error || query.error) && <p role='alert' className='text-red-700'>{extractApiMessage(save.error || query.error)}</p>}
        <ul className='space-y-3'>{query.data?.map(v=><li key={v.id}>{v.name} — {v.city}, {v.address}</li>)}</ul>
    </main>
}
