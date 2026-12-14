import { Clock3, Wallet } from 'lucide-react'

export function FinancePage() {
  return <div className="students-page finance-coming-soon">
    <section className="students-heading"><div><p className="eyebrow">GESTIÓN FINANCIERA</p><h1>Finanzas</h1><p className="students-subtitle">Las herramientas financieras de EduNation se encuentran en preparación.</p></div></section>
    <section className="finance-coming-soon-card">
      <div className="finance-coming-soon-icon"><Wallet size={30} /></div>
      <span className="finance-coming-soon-status"><Clock3 size={14} /> PRÓXIMAMENTE</span>
      <h2>Módulo financiero</h2>
      <p>Estamos preparando las funcionalidades de gestión financiera para una próxima etapa de EduNation.</p>
      <ul><li>Configuración financiera y conceptos de cobro</li><li>Cargos, pagos y estados de cuenta</li><li>Reportes financieros y consolidación de movimientos</li></ul>
      <small>Esta área todavía no está disponible para uso institucional.</small>
    </section>
  </div>
}
