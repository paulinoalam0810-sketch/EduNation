import { ArrowUpRight, BookOpenCheck, Clock3, FileBarChart, ReceiptText, ShieldCheck, Wallet } from 'lucide-react'

const upcomingAreas = [
  { icon: BookOpenCheck, title: 'Configuración financiera', description: 'Conceptos de cobro y parámetros institucionales.' },
  { icon: ReceiptText, title: 'Cargos y pagos', description: 'Registro y seguimiento de obligaciones y pagos.' },
  { icon: FileBarChart, title: 'Informes financieros', description: 'Reportes financieros y consolidación de movimientos.' },
]

export function FinancePage() {
  return (
    <div className="students-page finance-page">
      <section className="students-heading finance-heading">
        <div>
          <p className="eyebrow">GESTIÓN FINANCIERA</p>
          <h1>Finanzas</h1>
          <p className="students-subtitle">Una vista del espacio financiero institucional que estamos preparando.</p>
        </div>
        <span className="finance-coming-soon-status"><Clock3 size={14} /> PRÓXIMAMENTE</span>
      </section>

      <section className="finance-hero" aria-labelledby="finance-hero-title">
        <div className="finance-hero-copy">
          <span className="finance-hero-icon"><Wallet size={25} /></span>
          <p className="finance-kicker">PRÓXIMA ETAPA DE EDUNATION</p>
          <h2 id="finance-hero-title">Módulo financiero</h2>
          <p>Estamos diseñando herramientas para ayudar a cada institución a organizar sus procesos financieros con claridad y control.</p>
          <div className="finance-assurance"><ShieldCheck size={16} /> Esta sección aún no está habilitada para operaciones reales.</div>
        </div>
        <div className="finance-hero-art" aria-hidden="true">
          <div className="finance-art-orbit finance-art-orbit-one" />
          <div className="finance-art-orbit finance-art-orbit-two" />
          <div className="finance-art-card"><Wallet size={26} /><span>Gestión institucional</span><strong>Próximamente</strong><div><i /><i /><i /></div></div>
        </div>
      </section>

      <section className="finance-roadmap">
        <div className="finance-section-heading"><div><p className="eyebrow">HOJA DE RUTA</p><h2>Áreas en preparación</h2><p>Estas funcionalidades se habilitarán en futuras etapas.</p></div><span><Clock3 size={14} /> En desarrollo</span></div>
        <div className="finance-feature-grid">
          {upcomingAreas.map(({ icon: Icon, title, description }) => (
            <article className="finance-feature-card" key={title}>
              <span className="finance-feature-icon"><Icon size={20} /></span>
              <div><h3>{title}</h3><p>{description}</p></div>
              <span className="finance-feature-status">Próximamente <ArrowUpRight size={13} /></span>
            </article>
          ))}
        </div>
      </section>
      <p className="finance-footnote">No se pueden registrar cargos, pagos ni movimientos desde esta versión.</p>
    </div>
  )
}
