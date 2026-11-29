import { ArrowLeft, Construction } from 'lucide-react'
import { Link } from 'react-router-dom'

type Props = { title: string; description: string }

export function SectionPlaceholderPage({ title, description }: Props) {
  return (
    <section className="placeholder-page">
      <div className="placeholder-icon"><Construction size={25} /></div>
      <p className="eyebrow">MÓDULO DE EDUNATION</p>
      <h1>{title}</h1>
      <p>{description}</p>
      <span className="coming-soon">Preparando este módulo</span>
      <Link to="/" className="back-link"><ArrowLeft size={15} /> Volver al panel principal</Link>
    </section>
  )
}
