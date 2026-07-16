import { Link } from 'react-router-dom'
import { Icon } from '../components/Icon'

export function ForbiddenPage() { return <div className="center-page"><span><Icon name="shield" /></span><p className="eyebrow">Error 403</p><h1>Sin permiso para esta sección</h1><p>Tu rol no tiene autorización para acceder a este módulo.</p><Link className="button button--primary" to="/">Volver al dashboard</Link></div> }
export function NotFoundPage() { return <main className="center-page center-page--full"><span><Icon name="search" /></span><p className="eyebrow">Error 404</p><h1>Página no encontrada</h1><p>La dirección que ingresaste no existe o fue movida.</p><Link className="button button--primary" to="/">Ir al inicio</Link></main> }
