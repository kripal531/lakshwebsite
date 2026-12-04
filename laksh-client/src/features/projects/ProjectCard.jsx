import { Link } from 'react-router-dom'
import { SmartImage } from '../../components/ui/Media'
import { formatMonthYear } from '../../lib/format'

export default function ProjectCard({ project, eager = false, className = '' }) {
  const p = project
  return (
    <Link to={`/projects/${p.slug}`} className={`project-card ${className}`}>
      <div className="media-frame">
        <div className="badges">
          {p.isSample && <span className="badge badge--sample">Sample content</span>}
          <span className="badge badge--light">{p.status}</span>
        </div>
        <SmartImage src={p.coverThumbnailUrl || p.coverImageUrl} alt={`${p.title} — cover photograph`} eager={eager}
          placeholder="Project photograph to be added" />
      </div>
      <div className="project-card__body">
        <div className="project-card__meta">
          <span>{p.categoryName}</span>
          {p.location && <span aria-hidden="true">·</span>}
          {p.location && <span>{p.location}</span>}
          {p.completionDate && <><span aria-hidden="true">·</span><span>{formatMonthYear(p.completionDate)}</span></>}
        </div>
        <h3>{p.title}</h3>
        <p>{p.summary}</p>
      </div>
    </Link>
  )
}
