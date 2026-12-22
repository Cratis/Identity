// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import type { LinkedAccountKeys } from '@cratis/identity/Accounts';
import { type LinkedAccountsViewModel, useLinkedAccounts } from './LinkedAccountsViewModel';

/** Host styling and display customization; issuers and identifiers remain escaped React text. */
export interface LinkedAccountsOptions {
    className?: string;
    basePath?: string;
    heading?: string;
    renderKey?: (key: LinkedAccountKeys) => ReactNode;
}

/** Optional ready-to-use view backed by the host-configured Arc query and session-bound actions. */
export function LinkedAccounts(options: LinkedAccountsOptions) {
    const model = useLinkedAccounts(options);
    return <LinkedAccountsView {...options} model={model} />;
}

/** Presentation-only view; hosts can use the view model to render their own design system instead. */
export function LinkedAccountsView({ model, className, heading = 'Linked accounts', renderKey }: LinkedAccountsOptions & { model: LinkedAccountsViewModel }) {
    const describe = (key: LinkedAccountKeys) => key.displayIdentifier ?? key.idpIssuer;
    const details = (key: LinkedAccountKeys) => renderKey ? renderKey(key) : <>
        <h3>{key.idpIssuer}</h3>
        {key.displayIdentifier && <p>{key.displayIdentifier}</p>}
        {key.linkedAt && <p>Linked: <time dateTime={key.linkedAt.toISOString()}>{key.linkedAt.toLocaleString()}</time></p>}
    </>;

    return <section className={className} aria-label={heading} aria-busy={model.loading || model.pending}>
        <h2>{heading}</h2>
        {model.loading && <p role="status">Loading linked accounts…</p>}
        {model.loadFailed && <p role="alert">Could not load linked accounts. <button type="button" onClick={model.refresh}>Try again</button></p>}
        {!model.loading && !model.loadFailed && model.confirmed.length === 0 && model.pendingProposals.length === 0 && <p>No linked accounts.</p>}
        {!model.loadFailed && model.confirmed.length > 0 && <ul aria-label="Linked">{model.confirmed.map(key => <li key={String(key.linkId)}>
            {details(key)}
            <button type="button" aria-label={`Unlink ${describe(key)}`} disabled={model.pending} onClick={() => model.select(key)}>Unlink</button>
        </li>)}</ul>}
        {!model.loadFailed && model.pendingProposals.length > 0 && <>
            <h3>Pending links</h3>
            <ul aria-label="Pending">{model.pendingProposals.map(key => <li key={String(key.linkId)}>
                {details(key)}
                <p>Status: {key.state}</p>
                <button type="button" aria-label={`Confirm ${key.idpIssuer}`} disabled={model.pending} onClick={() => { void model.confirmProposal(key); }}>Confirm</button>
                <button type="button" aria-label={`Reject ${key.idpIssuer}`} disabled={model.pending} onClick={() => { void model.rejectProposal(key); }}>Reject</button>
            </li>)}</ul>
        </>}
        {model.selected && <div role="group" aria-label="Confirm unlink">
            <p>Unlink {describe(model.selected)}?</p>
            <button type="button" disabled={model.pending} onClick={() => { void model.unlink(); }}>{model.pending ? 'Unlinking…' : 'Confirm unlink'}</button>
            <button type="button" disabled={model.pending} onClick={model.cancel}>Cancel</button>
        </div>}
        {model.actionFailed && <p role="alert">{model.failure === 'reauthentication' ? <>
            Sign in again to make this change. {model.reauthenticate && <button type="button" onClick={model.reauthenticate}>Sign in again</button>}
        </> : model.failure === 'proof'
            ? 'This link needs a new sign-in with the account you are linking. That is not available yet.'
            : 'Could not complete the change. Try again.'}</p>}
    </section>;
}
