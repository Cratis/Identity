// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { DeclaredRoles } from '@cratis/identity.access-control/Declarations';
import { ReactNode, useState } from 'react';
import { AccessControlProps, productOf } from './AccessControlProps.js';
import { GroupsPage } from './Groups/GroupsPage.js';
import { HistoryPage } from './History/HistoryPage.js';
import { labels } from './labels.js';
import { MembersPage } from './Members/MembersPage.js';
import { NotConnected } from './NotConnected.js';
import { OwnershipPage } from './Ownership/OwnershipPage.js';
import { RolesPage } from './Roles/RolesPage.js';
import { SystemsPage } from './Systems/SystemsPage.js';
import { UndeclaredPage } from './Undeclared/UndeclaredPage.js';

/**
 * The pages access control has.
 */
export type AccessControlPage = 'members' | 'groups' | 'roles' | 'systems' | 'ownership' | 'history' | 'undeclared';

/**
 * Props for {@link AccessControlTabs}.
 */
export interface AccessControlTabsProps {
    /** The pages to offer. */
    pages: readonly AccessControlPage[];

    /** Whether the product has declared its roles. */
    isConnected: boolean;

    /** Renders a page. */
    render: (page: AccessControlPage) => ReactNode;
}

/**
 * Shows the access control pages as tabs, or {@link NotConnected} before the product has declared its roles.
 */
export const AccessControlTabs = ({ pages, isConnected, render }: AccessControlTabsProps) => {
    const [current, setCurrent] = useState<AccessControlPage>(pages[0] ?? 'members');
    if (!isConnected) {
        return <NotConnected />;
    }

    return (
        <div className='access-control'>
            <div className='access-control__tabs' role='tablist'>
                {pages.map(page => (
                    <button key={page} type='button' role='tab' className='access-control__tab' aria-selected={page === current} onClick={() => setCurrent(page)}>
                        {labels.tabs[page]}
                    </button>
                ))}
            </div>
            <div role='tabpanel'>{render(current)}</div>
        </div>
    );
};

/**
 * Props for {@link AccessControlPages}.
 */
export interface AccessControlPagesProps extends AccessControlProps {
    /** The pages to offer, in order; every page when not given. */
    pages?: readonly AccessControlPage[];
}

const allPages: readonly AccessControlPage[] = ['members', 'groups', 'roles', 'systems', 'ownership', 'history', 'undeclared'];

/**
 * Every access control page of a tenant of a product, as tabs. Render it inside a `CratisComponentsProvider` and an Arc
 * provider pointing at the host that serves the access control commands and queries.
 */
export const AccessControlPages = ({ product, tenant, pages = allPages }: AccessControlPagesProps) => {
    const [roles] = DeclaredRoles.use({ product: productOf(product) });
    const isConnected = !roles.isSuccess || roles.data.some(role => !role.isAccessControlRole);
    const props = { product, tenant };

    return (
        <AccessControlTabs
            pages={pages}
            isConnected={isConnected}
            render={page => {
                switch (page) {
                    case 'groups': return <GroupsPage {...props} />;
                    case 'roles': return <RolesPage {...props} />;
                    case 'systems': return <SystemsPage {...props} />;
                    case 'ownership': return <OwnershipPage {...props} />;
                    case 'history': return <HistoryPage {...props} />;
                    case 'undeclared': return <UndeclaredPage {...props} />;
                    default: return <MembersPage {...props} />;
                }
            }} />
    );
};
