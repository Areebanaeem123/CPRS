import { useState } from 'react'
import { Check, CreditCard, X } from 'lucide-react'

type MembershipType = {
    id: number
    name: string
    price: number
    urgent: boolean
}

const membershipTypes: MembershipType[] = [
    { id: 2, name: 'One Year', price: 1050, urgent: false },
    { id: 1, name: 'Life Time', price: 5050, urgent: false },
    { id: 4, name: 'One Year Urgent', price: 3050, urgent: true },
    { id: 5, name: 'Life Time Urgent', price: 7050, urgent: true },
]

export function SubmissionTypeDialog({
    isOpen,
    isSubmitting = false,
    error,
    onCancel,
    onSelect,
}: {
    isOpen: boolean
    isSubmitting?: boolean
    error?: string
    onCancel: () => void
    onSelect: (typeId: number) => void
}) {
    const [selectedId, setSelectedId] = useState<number | null>(null)

    if (!isOpen) return null

    return (
        <div className="modal-backdrop modal-backdrop-dark" onClick={isSubmitting ? undefined : onCancel}>
            <div
                className="application-modal submission-type-modal"
                role="dialog"
                aria-modal="true"
                aria-labelledby="submission-type-title"
                onClick={(event) => event.stopPropagation()}
            >
                <div className="modal-top">
                    <span className="modal-icon"><CreditCard size={20} /></span>
                    <button type="button" className="icon-button modal-close" onClick={onCancel} disabled={isSubmitting} aria-label="Close membership type selection"><X size={18} /></button>
                </div>
                <h2 id="submission-type-title">Select membership type</h2>
                <p className="modal-intro">Choose your membership duration and processing option.</p>

                <fieldset className="membership-select">
                    <legend className="sr-only">Membership duration and processing option</legend>
                    {membershipTypes.map((type) => (
                        <label key={type.id} className={`membership-option ${selectedId === type.id ? 'selected' : ''}`}>
                            <input
                                type="radio"
                                name="membership-type"
                                value={type.id}
                                checked={selectedId === type.id}
                                onChange={() => setSelectedId(type.id)}
                                disabled={isSubmitting}
                            />
                            <span className="radio-check" aria-hidden="true">{selectedId === type.id ? <Check size={12} /> : null}</span>
                            <span className="option-copy">
                                <strong>{type.urgent ? type.name.replace(' Urgent', '') : type.name}</strong>
                                {type.urgent && <small className="submission-priority">Priority</small>}
                            </span>
                            <strong className="submission-price">{type.price.toLocaleString()} PKR</strong>
                        </label>
                    ))}
                </fieldset>

                {error && <p className="dialog-submit-error" role="alert">{error}</p>}

                <div className="modal-actions">
                    <button type="button" className="button-secondary" onClick={onCancel} disabled={isSubmitting}>Cancel</button>
                    <button
                        type="button"
                        className="button-primary"
                        onClick={() => {
                            if (selectedId !== null) onSelect(selectedId)
                        }}
                        disabled={selectedId === null || isSubmitting}
                    >
                        {isSubmitting ? 'Submitting…' : 'Confirm'}
                    </button>
                </div>
            </div>
        </div>
    )
}
