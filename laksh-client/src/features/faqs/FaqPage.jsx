import Seo from '../../components/ui/Seo'
import { CtaBand, PageHero } from '../../components/ui/Blocks'
import { AsyncView } from '../../components/ui/States'
import { useAsync } from '../../hooks/useAsync'
import { useReveal } from '../../hooks/useReveal'
import { publicApi } from '../../lib/publicApi'

export default function FaqPage() {
  const state = useAsync(() => publicApi.faqs(), [])
  useReveal(state.loading)

  const groups = (state.data || []).reduce((acc, f) => {
    const key = f.category || 'General'
    ;(acc[key] ||= []).push(f)
    return acc
  }, {})

  const jsonLd = state.data?.length ? {
    '@context': 'https://schema.org',
    '@type': 'FAQPage',
    mainEntity: state.data.map((f) => ({ '@type': 'Question', name: f.question, acceptedAnswer: { '@type': 'Answer', text: f.answer } })),
  } : null

  return (
    <>
      <Seo title="FAQs" description="Answers to common questions about estimates, site visits, timelines and working with Laksh Suthar." jsonLd={jsonLd} />
      <PageHero eyebrow="FAQs" title="Frequently asked questions" crumbs={[{ label: 'FAQs' }]}
        lead="Can’t find your answer? Send us a message and we’ll be glad to help." />
      <section className="section">
        <div className="container-narrow">
          <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="FAQs will be added soon.">
            {() => Object.entries(groups).map(([name, items]) => (
              <div key={name} className="faq-group reveal">
                <h2>{name}</h2>
                {items.map((f) => (
                  <details key={f.id} className="faq">
                    <summary>{f.question}<span className="plus" aria-hidden="true" /></summary>
                    <div className="faq__answer">{f.answer}</div>
                  </details>
                ))}
              </div>
            ))}
          </AsyncView>
        </div>
      </section>
      <CtaBand title="Still have a question?" />
    </>
  )
}
