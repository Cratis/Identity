// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

vi.mock('@cratis/identity.access-control/Declarations', () => ({}));
vi.mock('@cratis/identity.access-control/Members', () => ({}));
vi.mock('@cratis/identity.access-control/Groups', () => ({}));
vi.mock('@cratis/identity.access-control/Systems', () => ({}));
vi.mock('@cratis/identity.access-control/History', () => ({}));
vi.mock('@cratis/identity.access-control', () => ({}));

const { AccessControlTabs } = await import('../AccessControlPages');

afterEach(cleanup);

describe('when rendering the access control tabs', () => {
    it('says the product is not connected before it declared its roles', () => {
        render(<AccessControlTabs pages={['members']} isConnected={false} render={page => <p>{page}</p>} />);
        expect(screen.getByText('Not connected')).toBeDefined();
        expect(screen.queryByRole('tablist')).toBeNull();
    });

    it('shows the first page', () => {
        render(<AccessControlTabs pages={['members', 'groups']} isConnected render={page => <p>page {page}</p>} />);
        expect(screen.getByText('page members')).toBeDefined();
    });

    it('shows the page of the tab clicked', () => {
        render(<AccessControlTabs pages={['members', 'groups']} isConnected render={page => <p>page {page}</p>} />);
        fireEvent.click(screen.getByRole('tab', { name: 'Groups' }));
        expect(screen.getByText('page groups')).toBeDefined();
    });
});
