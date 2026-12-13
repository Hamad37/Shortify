import { ChartNoAxesColumn, Clock3, TextCursorInput } from 'lucide-react'
import { Link } from 'react-router'
import { ShortenForm } from '../components/ShortenForm'

const features = [
  { icon: TextCursorInput, name: 'Custom aliases', detail: 'Choose a memorable name for your link.' },
  { icon: Clock3, name: 'Link expiration', detail: 'Set a date and time for your link to expire.' },
  { icon: ChartNoAxesColumn, name: 'Click tracking', detail: 'Count every visit to your short link.' },
]

function PaperPlane() {
  return (
    <svg viewBox="0 0 300 112" className="mx-auto w-56 sm:w-[280px]" aria-hidden="true">
      <path d="M14 72C50 104 122 100 117 65C111 33 45 72 98 91Q133 105 163 66"
        stroke="currentColor" className="text-accent opacity-55" strokeWidth="2" strokeDasharray="5 6" fill="none" strokeLinecap="round" />
      <g strokeLinejoin="round" strokeLinecap="round">
        <path d="M124 38 224 10 174 57Z" fill="#a69aff" />
        <path d="M160 50 224 10 161 79Z" fill="#5032cf" />
        <path d="M161 79 173 54 187 63Z" fill="#35238a" />
        <path d="M168 56 224 10 201 86Z" fill="#765afb" />
        <path d="M168 56 224 10 185 60 201 86Z" fill="#6445eb" />
        <path d="M160 50 224 10 168 56 161 79Z" fill="#c6bdff" />
      </g>
      <path fill="#9b87fa" d="M86 13q1 10 10 11-9 1-10 11-1-10-10-11 9-1 10-11m157 41q1 8 8 9-7 1-8 9-1-8-8-9 7-1 8-9"/>
      <circle cx="265" cy="39" r="2.5" fill="#c2b5fe"/>
    </svg>
  )
}

export function HomePage({ signedIn }: { signedIn: boolean }) {
  return (
    <main className="home mx-auto max-w-[856px] px-5 pb-16 sm:px-7">
      <div className="text-center">
        <PaperPlane />
        <h1 className="mt-3 text-[clamp(2.35rem,5.3vw,3.875rem)] leading-[1.1] font-bold tracking-[-0.061em]">
          Short links, <span className="inline-block text-accent">made simple.</span>
        </h1>
        <p className="mt-4 text-base leading-relaxed tracking-[-0.015em] text-muted sm:text-lg">
          Turn long URLs into clean, shareable links in seconds.
        </p>
      </div>
      {signedIn ? <ShortenForm /> :
        <div className="mt-8 flex flex-wrap items-center justify-center gap-6">
          <Link className="primary" to="/register">Create account</Link>
          <Link className="font-semibold text-accent hover:underline" to="/login">Sign in</Link>
        </div>}
      <ul className="mx-auto mt-10 grid max-w-[740px] gap-6 px-2 sm:mt-14 sm:grid-cols-3 sm:gap-9">
        {features.map(({ icon: Icon, name, detail }) => (
          <li key={name} className="flex gap-4 sm:flex-col sm:items-center sm:gap-3 sm:text-center">
            <div className="grid size-11 shrink-0 place-items-center rounded-xl bg-tint text-accent">
              <Icon size={23} strokeWidth={1.85} />
            </div>
            <div>
              <h2 className="font-semibold tracking-tight">{name}</h2>
              <p className="mt-1 text-sm leading-relaxed text-muted">{detail}</p>
            </div>
          </li>
        ))}
      </ul>
    </main>
  )
}
