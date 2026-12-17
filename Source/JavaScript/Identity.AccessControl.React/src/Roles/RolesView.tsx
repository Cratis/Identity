// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Column, DataTableCore } from '@cratis/components/DataTables';
import { Tag } from '@cratis/components/Display';
import { labels } from '../labels.js';
import { LoadState, statusOf } from '../status.js';

/**
 * A role as the roles view shows it.
 */
export interface RoleRow {
    /** The name of the role. */
    name: string;

    /** What the role is for. */
    description: string;

    /** The roles holding it also gives. */
    carries: readonly string[];

    /** Whether only the operator assigns it. */
    operatorOnly: boolean;

    /** Whether it is one of Cratis Identity's own roles. */
    isAccessControlRole: boolean;

    /** Whether it is for the organization that owns the solution. */
    systemOwner: boolean;
}

/**
 * An operation as the roles view shows it.
 */
export interface OperationRow {
    /** Command or Query. */
    kind: string;

    /** The name of the operation. */
    name: string;

    /** The roles of which a caller must hold one. */
    roles: readonly string[];

    /** Whether anonymous callers may use it. */
    allowsAnonymous: boolean;
}

/**
 * Props for {@link RolesView}.
 */
export interface RolesViewProps extends LoadState {
    /** The roles of the product. */
    roles: readonly RoleRow[];

    /** The operations of the product. */
    operations: readonly OperationRow[];
}

/**
 * Shows the roles a product declares and what its operations require. Read only: the product defines its roles.
 */
export const RolesView = ({ roles, operations, ...state }: RolesViewProps) => (
    <section className='access-control-page' aria-labelledby='access-control-roles-title'>
        <h2 id='access-control-roles-title' className='access-control-page__title'>{labels.roles.title}</h2>
        <p>{labels.roles.description}</p>
        <DataTableCore<RoleRow>
            data={[...roles]}
            dataKey='name'
            status={statusOf(state)}
            emptyMessage={labels.roles.empty}
            loadingMessage={labels.common.loading}
            failureMessage={labels.common.failed}
            unauthorizedMessage={labels.common.unauthorized}>
            <Column<RoleRow> header={labels.roles.name} body={row => row.name} />
            <Column<RoleRow> header={labels.roles.about} body={row => row.description} />
            <Column<RoleRow> header={labels.roles.carries} body={row => <span className='access-control-roles'>{row.carries.map(role => <Tag key={role} value={role} />)}</span>} />
            <Column<RoleRow>
                header=''
                body={row => (
                    <span className='access-control-roles'>
                        {row.operatorOnly && <Tag severity='warn' value={labels.roles.operatorOnly} />}
                        {row.systemOwner && <Tag severity='contrast' value={labels.roles.systemOwner} />}
                        {row.isAccessControlRole && <Tag severity='info' value={labels.roles.identityRole} />}
                    </span>
                )} />
        </DataTableCore>
        <h3>{labels.roles.operations}</h3>
        <DataTableCore<OperationRow>
            data={[...operations]}
            dataKey='name'
            status={statusOf(state)}
            emptyMessage={labels.roles.noOperations}
            loadingMessage={labels.common.loading}
            failureMessage={labels.common.failed}
            unauthorizedMessage={labels.common.unauthorized}>
            <Column<OperationRow> header={labels.roles.kind} body={row => row.kind} />
            <Column<OperationRow> header={labels.roles.operation} body={row => row.name} />
            <Column<OperationRow>
                header={labels.roles.requires}
                body={row => row.allowsAnonymous
                    ? <Tag value={labels.roles.anonymous} />
                    : <span className='access-control-roles'>{row.roles.map(role => <Tag key={role} value={role} />)}</span>} />
        </DataTableCore>
    </section>
);
