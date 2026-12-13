// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Column, DataTableCore } from '@cratis/components/DataTables';
import { labels } from '../labels.js';
import { LoadState, statusOf } from '../status.js';

/**
 * A role that is assigned but not declared.
 */
export interface UndeclaredRow {
    /** The tenant; empty for machine callers. */
    tenant: string;

    /** Who holds it, as text. */
    holder: string;

    /** The role. */
    role: string;
}

/**
 * Props for {@link UndeclaredView}.
 */
export interface UndeclaredViewProps extends LoadState {
    /** The undeclared assignments. */
    assignments: readonly UndeclaredRow[];
}

/**
 * Shows the roles that are assigned but that the product does not declare: kept, but never effective.
 */
export const UndeclaredView = ({ assignments, ...state }: UndeclaredViewProps) => (
    <section className='access-control-page' aria-labelledby='access-control-undeclared-title'>
        <h2 id='access-control-undeclared-title' className='access-control-page__title'>{labels.undeclared.title}</h2>
        <p>{labels.undeclared.description}</p>
        <DataTableCore<UndeclaredRow>
            data={[...assignments]}
            status={statusOf(state)}
            emptyMessage={labels.undeclared.empty}
            loadingMessage={labels.common.loading}
            failureMessage={labels.common.failed}
            unauthorizedMessage={labels.common.unauthorized}>
            <Column<UndeclaredRow> header={labels.undeclared.holder} body={row => row.holder} />
            <Column<UndeclaredRow> header={labels.common.role} body={row => row.role} />
        </DataTableCore>
    </section>
);
