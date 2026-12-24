import { useEffect, useRef, useState } from 'react'
import { CheckCircle2, GraduationCap, X } from 'lucide-react'
import { getCgAasLookups, type CgAasLookups } from './api'

type EligibilityMembership = 'Computing Graduate' | 'Computing Professional' | 'Computing Associate'
type NceacUniversityDetails = {
  nceacAccredited: boolean
  instituteId: number
  programCategoryId: number
  universityName: string
  programName: string
  batchYear: number
  batch: string
  sessionId: number
  session: string
  completionYear: number
}

const eligibilityDetails: Record<EligibilityMembership, { criteria: string[]; fees: { label: string; amount: string }[] }> = {
  'Computing Graduate': {
    criteria: [
      'Computing Graduate (CG) should have graduated from an accredited computing program from Pakistan, or from an HEC recognized foreign university.',
      'Those Computing Graduate (CG) who must have completed their degree and have transcript or degree in hand.',
    ],
    fees: [
      { label: 'Annual Fee', amount: '1,050/- PKR' },
      { label: 'Life Membership', amount: '5,050/- PKR' },
      { label: 'Urgent Membership Fee', amount: '2,000/- PKR' },
    ],
  },
  'Computing Associate': {
    criteria: [
      'Computing Associate (CA) is open to computing professionals who do not hold a graduate qualification in Computing but work in the computing industry or field (for example as computer operators or computing associates), with proof to support the application.',
      'Computing graduates from non-accredited institutions may also register as CA (cards issued to those who graduated up to Fall 2026).',
    ],
    fees: [
      { label: 'Annual Fee', amount: '1,000/- PKR' },
      { label: 'Life Membership', amount: '10,000/- PKR' },
      { label: 'Proposed annual fee (not approved)', amount: '2,050/- PKR' },
      { label: 'Proposed life fee (not approved)', amount: '10,050/- PKR' },
    ],
  },
  'Computing Professional': {
    criteria: [
      'Computing Professional (CP) is open to computing graduates who have earned five (5) years of relevant computing experience after completing 16 years of education from an accredited program, with proof (experience letter) to support the application.',
      'Computing graduates from non-accredited programs may register as CP after earning seven (7) years of relevant computing experience after completing 16 years of education, with HEC-attested degree and experience letter.',
      'Computing graduates from non-accredited programs with five (5) years of relevant computing experience may register as CP after passing the Professional Competence Exam (PCE) conducted by NCEAC. The PCE fee is Rs 2,000 per attempt.',
    ],
    fees: [
      { label: 'Upgrade from Computing Graduate (CG) — Life Membership', amount: '5,000/- PKR' },
      { label: 'Proposed upgrade life fee (not approved)', amount: '5,050/- PKR' },
      { label: 'CP (if not already a Computing Graduate) — Life Membership', amount: '10,000/- PKR' },
      { label: 'Proposed CP life fee (not approved)', amount: '10,050/- PKR' },
      { label: 'Professional Competence Exam (PCE) — per attempt', amount: '2,000/- PKR' },
    ],
  },
}

export function EligibilityDialog({ membership, onAgree, onClose }: { membership: EligibilityMembership; onAgree: (details: NceacUniversityDetails | null) => Promise<void> | void; onClose: () => void }) {
  const agreeRef = useRef<HTMLButtonElement>(null)
  const { criteria, fees } = eligibilityDetails[membership]
  const [nceacAccredited, setNceacAccredited] = useState(false)
  const [lookups, setLookups] = useState<CgAasLookups | null>(null)
  const [lookupError, setLookupError] = useState('')
  const [submitError, setSubmitError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [instituteId, setInstituteId] = useState('')
  const [programCategoryId, setProgramCategoryId] = useState('')
  const [batchYear, setBatchYear] = useState('')
  const [sessionId, setSessionId] = useState('')
  const [completionYear, setCompletionYear] = useState('')
  const currentYear = new Date().getFullYear()
  const completionYearNumber = Number(completionYear)
  const minimumCompletionDuration = sessionId === String(0) ? 3 : 4
  const minimumCompletionYear = Number(batchYear) + minimumCompletionDuration
  const completionYearError = completionYear && batchYear && sessionId !== ''
    ? !Number.isInteger(completionYearNumber)
      ? 'Enter a whole completion year.'
      : completionYearNumber < minimumCompletionYear
        ? `Completion year must be at least ${minimumCompletionDuration} years after the batch year (${minimumCompletionYear} or later).`
        : completionYearNumber > currentYear
          ? `Completion year cannot be later than ${currentYear}.`
          : ''
    : ''
  const detailsComplete = Number(instituteId) > 0 && Number(programCategoryId) > 0 && Number(batchYear) >= 1975 && sessionId !== '' && completionYear !== '' && Number.isInteger(completionYearNumber) && completionYearNumber >= minimumCompletionYear && completionYearNumber <= currentYear
  const canAgree = membership !== 'Computing Graduate' || (nceacAccredited && detailsComplete && lookups !== null && !lookupError)

  useEffect(() => {
    if (membership !== 'Computing Graduate') return

    let isCurrent = true
    getCgAasLookups()
      .then((result) => {
        if (isCurrent) setLookups(result)
      })
      .catch((error: unknown) => {
        if (isCurrent) setLookupError(error instanceof Error ? error.message : 'Could not load eligibility choices.')
      })
    return () => { isCurrent = false }
  }, [membership])

  const handleAgree = async () => {
    setSubmitError('')
    setIsSubmitting(true)
    try {
      if (membership === 'Computing Graduate') {
        const selectedInstitute = lookups?.institutes.find((option) => option.id === Number(instituteId))
        const selectedProgram = lookups?.programCategories.find((option) => option.id === Number(programCategoryId))
        const selectedBatch = lookups?.batchYears.find((option) => option.id === Number(batchYear))
        const selectedSession = lookups?.sessions.find((option) => option.id === Number(sessionId))
        if (!selectedInstitute || !selectedProgram || !selectedBatch || !selectedSession) {
          setSubmitError('Choose valid university, program, batch, and session values.')
          return
        }
        await onAgree({
          nceacAccredited,
          instituteId: selectedInstitute.id,
          programCategoryId: selectedProgram.id,
          universityName: selectedInstitute.name,
          programName: selectedProgram.name,
          batchYear: selectedBatch.id,
          batch: selectedBatch.name,
          sessionId: selectedSession.id,
          session: selectedSession.name,
          completionYear: Number(completionYear),
        })
      } else {
        await onAgree(null)
      }
    } catch (error) {
      setSubmitError(error instanceof Error ? error.message : 'The application could not be started.')
    } finally {
      setIsSubmitting(false)
    }
  }

  useEffect(() => {
    agreeRef.current?.focus()
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', handleKey)
    return () => document.removeEventListener('keydown', handleKey)
  }, [onClose])

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div
        className="application-modal eligibility-modal"
        role="dialog"
        aria-modal="true"
        aria-labelledby="eligibility-title"
        onClick={(event) => event.stopPropagation()}
      >
        <div className="modal-top">
          <span className="modal-icon"><GraduationCap size={20} /></span>
          <button className="icon-button modal-close" onClick={onClose} aria-label="Close eligibility criteria"><X size={18} /></button>
        </div>
        <p className="eyebrow">{membership}</p>
        <h2 id="eligibility-title">Eligibility criteria</h2>
        <p className="modal-intro">Please confirm you meet the following requirements before starting your application.</p>

        {membership === 'Computing Graduate' ? (
          <>
            <ol className="eligibility-list">
              <li>
                <span className="eligibility-marker" aria-hidden="true">a)</span>
                <p>{criteria[0]}</p>
              </li>
            </ol>
            <div className="eligibility-verification">
              <label className="wizard-check">
                <input type="checkbox" checked={nceacAccredited} required aria-required="true" onChange={(event) => {
                  const checked = event.target.checked
                  setNceacAccredited(checked)
                  setSubmitError('')
                  if (!checked) {
                    setInstituteId('')
                    setProgramCategoryId('')
                    setBatchYear('')
                    setSessionId('')
                    setCompletionYear('')
                  }
                }} />
                <span>Is your university accredited by NCEAC? <span className="required-star" aria-label="required">*</span></span>
              </label>
              {nceacAccredited ? (
                <>
                  <h3 className="eligibility-subheading">Verify your identity</h3>
                  <div className="wizard-grid eligibility-university-fields">
                    <label className="form-field wizard-field">
                      <span>University</span>
                      <select required value={instituteId} onChange={(event) => setInstituteId(event.target.value)} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select university…</option>
                        {lookups?.institutes.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Program</span>
                      <select required value={programCategoryId} onChange={(event) => setProgramCategoryId(event.target.value)} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select program…</option>
                        {lookups?.programCategories.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Batch</span>
                      <select required value={batchYear} onChange={(event) => setBatchYear(event.target.value)} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select batch…</option>
                        {lookups?.batchYears.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Session</span>
                      <select required value={sessionId} onChange={(event) => setSessionId(event.target.value)} disabled={!lookups || Boolean(lookupError)}>
                        <option value="" disabled>Select session…</option>
                        {lookups?.sessions.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
                      </select>
                    </label>
                    <label className="form-field wizard-field">
                      <span>Completion year</span>
                      <input
                        type="number"
                        min={batchYear ? minimumCompletionYear : 1979}
                        max={currentYear}
                        step={1}
                        required
                        value={completionYear}
                        aria-invalid={Boolean(completionYearError)}
                        aria-describedby={completionYearError ? 'completion-year-error' : undefined}
                        onChange={(event) => setCompletionYear(event.target.value)}
                      />
                      {completionYearError && <span id="completion-year-error" role="alert">{completionYearError}</span>}
                    </label>
                  </div>
                  {lookupError && <p role="alert">{lookupError}</p>}
                  {!lookups && !lookupError && <p role="status">Loading university and program choices…</p>}
                  {submitError && <p role="alert">{submitError}</p>}
                </>
              ) : (
                <p className="eligibility-foreign-note">If your university is not NCEAC-accredited, you may continue only if it is an HEC-recognized foreign university.</p>
              )}
            </div>
            <ol className="eligibility-list" start={2}>
              {criteria.slice(1).map((item, index) => (
                <li key={item}>
                  <span className="eligibility-marker" aria-hidden="true">{String.fromCharCode(98 + index)})</span>
                  <p>{item}</p>
                </li>
              ))}
            </ol>
          </>
        ) : (
          <ol className="eligibility-list">
            {criteria.map((item, index) => (
              <li key={item}>
                <span className="eligibility-marker" aria-hidden="true">{String.fromCharCode(97 + index)})</span>
                <p>{item}</p>
              </li>
            ))}
          </ol>
        )}

        <h3 className="eligibility-subheading">Membership fee</h3>
        <dl className="fee-grid">
          {fees.map((fee) => (
            <div key={fee.label} className="fee-item">
              <dt>{fee.label}</dt>
              <dd>{fee.amount}</dd>
            </div>
          ))}
        </dl>

        <div className="modal-actions eligibility-actions">
          <button className="button-secondary" onClick={onClose}>Cancel</button>
          <button ref={agreeRef} className="button-primary" disabled={!canAgree || isSubmitting} onClick={handleAgree}>
            <CheckCircle2 size={16} /> {isSubmitting ? 'Starting application…' : 'I agree that I am eligible for this Membership'}
          </button>
        </div>
      </div>
    </div>
  )
}
