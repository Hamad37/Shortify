import { Link, useLocation, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'
import { AnalyticsPanel } from '../components/AnalyticsPanel'

export function LinkDetailsPage() {
  const { id } = useParams()
  const { search } = useLocation()
  return (
    <main className="dashboard mx-auto max-w-[1000px] px-5 pt-8 pb-16 sm:px-10">
      <Link to={'/dashboard' + search} className="inline-flex items-center gap-2 text-sm font-medium text-accent hover:underline">
        <ArrowLeft size={16} />Back to dashboard
      </Link>
      <h1 className="mt-5 text-3xl font-bold tracking-tight">Link details</h1>
      {id && /^[1-9]\d*$/.test(id) ? <AnalyticsPanel key={id} id={id} /> : <p className="error mt-6">Invalid link ID.</p>}
    </main>
  )
}
