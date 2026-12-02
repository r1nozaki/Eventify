'use client'
import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { apiClient } from '@/lib/api/client'
import { extractApiMessage } from '@/lib/apiError'
import { Button } from '@/components/core/Button/Button'
import { useAuth } from '@/contexts/authContext'

export default function UsersPage() {
    const { user } = useAuth()
    const [search, setSearch] = useState('')
    const client = useQueryClient()
    const query = useQuery({queryKey:['users',search],enabled:user?.role==='Admin',queryFn:async() =>
        (await apiClient.get<{id:string;username:string;email:string;role:string}[]>('/api/users',{params:{search}})).data})
    const promote = useMutation({mutationFn:(id:string)=>apiClient.put(`/api/users/${id}/organizer`),onSuccess:()=>client.invalidateQueries({queryKey:['users']})})
    if(user?.role!=='Admin') return <p className='p-10'>Керування ролями доступне адміністратору.</p>
    return <main className='mx-auto max-w-3xl space-y-6 px-4 py-10'>
        <h1 className='text-3xl font-bold'>Організатори</h1>
        <p>Призначте роль зареєстрованому користувачу. Після призначення йому потрібно увійти повторно.</p>
        <label className='block'>Пошук за іменем або email<input className='block w-full rounded border p-2' value={search} onChange={e=>setSearch(e.target.value)}/></label>
        {(query.error || promote.error) && <p role='alert' className='text-red-700'>{extractApiMessage(query.error || promote.error)}</p>}
        <ul className='space-y-3'>{query.data?.map(x=><li key={x.id} className='flex flex-wrap items-center justify-between gap-3 border-b py-3'>
            <span>{x.username} — {x.email} ({x.role})</span>
            {x.role==='User' && <Button disabled={promote.isPending} onClick={()=>promote.mutate(x.id)}>Призначити організатором</Button>}
        </li>)}</ul>
    </main>
}
