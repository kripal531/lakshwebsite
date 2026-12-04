import { Link } from 'react-router-dom'
import Icon from '../../components/ui/Icon'

export default function ServiceCard({ service, index }) {
  return (
    <Link to={`/services/${service.slug}`} className="service-card">
      <span className="service-card__num">{String(index + 1).padStart(2, '0')}</span>
      <Icon name={service.icon || 'structure'} className="service-card__icon" />
      <h3>{service.title}</h3>
      <p>{service.shortDescription}</p>
      <span className="link-arrow">Explore <Icon name="arrow" /></span>
    </Link>
  )
}
