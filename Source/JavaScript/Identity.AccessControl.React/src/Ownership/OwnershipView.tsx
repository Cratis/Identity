// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, TextInput } from '@cratis/components/Common';
import { useEffect, useState } from 'react';
import { labels } from '../labels.js';
import { LoadState } from '../status.js';

/**
 * Which tenant owns the product, as the ownership view shows it.
 */
export interface OwnershipRow {
    /** The owner tenant; empty when there is none. */
    ownerTenant: string;

    /** Whether the people of the owner tenant may enter every tenant. */
    mayEnterAnyTenant: boolean;

    /** Whether the operator decided it. */
    isDecided: boolean;
}

/**
 * Props for {@link OwnershipView}.
 */
export interface OwnershipViewProps extends LoadState {
    /** What is held now. */
    ownership: OwnershipRow;

    /** Whether a change is being made. */
    isBusy?: boolean;

    /** Called to decide the owner tenant, and whether its people may enter every tenant. */
    onSave: (ownerTenant: string, mayEnterAnyTenant: boolean) => void;
}

/**
 * Shows which tenant owns the product, and decides it. For the operator.
 */
export const OwnershipView = ({ ownership, isBusy, onSave }: OwnershipViewProps) => {
    const [ownerTenant, setOwnerTenant] = useState(ownership.ownerTenant);
    const [mayEnterAnyTenant, setMayEnterAnyTenant] = useState(ownership.mayEnterAnyTenant);
    useEffect(() => {
        setOwnerTenant(ownership.ownerTenant);
        setMayEnterAnyTenant(ownership.mayEnterAnyTenant);
    }, [ownership.ownerTenant, ownership.mayEnterAnyTenant]);

    return (
        <section className='access-control-page' aria-labelledby='access-control-ownership-title'>
            <h2 id='access-control-ownership-title' className='access-control-page__title'>{labels.ownership.title}</h2>
            <p>{labels.ownership.description}</p>
            <p>{ownership.isDecided ? labels.ownership.decided : labels.ownership.configured}</p>
            <form className='access-control-form' onSubmit={event => event.preventDefault()}>
                <label className='access-control-field'>
                    <span>{labels.ownership.ownerTenant}</span>
                    <TextInput aria-label={labels.ownership.ownerTenant} value={ownerTenant} onChange={setOwnerTenant} autoComplete='off' />
                </label>
                <label className='access-control-field'>
                    <input
                        type='checkbox'
                        aria-label={labels.ownership.mayEnterAnyTenant}
                        checked={mayEnterAnyTenant}
                        onChange={event => setMayEnterAnyTenant(event.target.checked)} />
                    <span>{labels.ownership.mayEnterAnyTenant}</span>
                </label>
                <Button label={labels.ownership.save} disabled={isBusy} onClick={() => onSave(ownerTenant.trim(), mayEnterAnyTenant)} />
            </form>
        </section>
    );
};
