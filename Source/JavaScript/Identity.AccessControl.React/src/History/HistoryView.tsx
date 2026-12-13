// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Column, DataTableCore } from '@cratis/components/DataTables';
import { labels } from '../labels.js';
import { LoadState, statusOf } from '../status.js';

/**
 * A decision as the history shows it.
 */
export interface HistoryRow {
    /** When it was decided. */
    decidedAt: Date;

    /** Who decided, by name. */
    decidedBy: string;

    /** What was decided, such as RoleAssignedToMember. */
    decision: string;

    /** What it was about: a member, a group and a role, as text. */
    about: string;
}

/**
 * Props for {@link HistoryView}.
 */
export interface HistoryViewProps extends LoadState {
    /** The decisions, newest first. */
    entries: readonly HistoryRow[];

    /** The locale dates are shown in; the browser's when not given. */
    locale?: string;
}

/**
 * Turns the name of a decision into words: RoleAssignedToMember becomes "Role assigned to member".
 * @param decision The name of the decision.
 * @returns The words.
 */
export const describeDecision = (decision: string) => {
    const words = decision.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
    return words.charAt(0).toUpperCase() + words.slice(1);
};

/**
 * Shows what has been decided about access in a tenant, newest first.
 */
export const HistoryView = ({ entries, locale, ...state }: HistoryViewProps) => (
    <section className='access-control-page' aria-labelledby='access-control-history-title'>
        <h2 id='access-control-history-title' className='access-control-page__title'>{labels.history.title}</h2>
        <DataTableCore<HistoryRow>
            data={[...entries]}
            status={statusOf(state)}
            emptyMessage={labels.history.empty}
            loadingMessage={labels.common.loading}
            failureMessage={labels.common.failed}
            unauthorizedMessage={labels.common.unauthorized}>
            <Column<HistoryRow> header={labels.history.when} body={row => new Date(row.decidedAt).toLocaleString(locale)} />
            <Column<HistoryRow> header={labels.history.who} body={row => row.decidedBy} />
            <Column<HistoryRow> header={labels.history.what} body={row => describeDecision(row.decision)} />
            <Column<HistoryRow> header={labels.history.about} body={row => row.about} />
        </DataTableCore>
    </section>
);
