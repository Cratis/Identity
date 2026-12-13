// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SystemsView, SystemsViewProps } from '../SystemsView';

afterEach(cleanup);

const renderSystems = () => {
    const props: SystemsViewProps = {
        systems: [{ client: '', roles: ['Viewer'] }, { client: 'ci', roles: ['Maintainer'] }],
        roles: ['Maintainer', 'Viewer'],
        onAssign: vi.fn(),
        onWithdraw: vi.fn()
    };
    render(<SystemsView {...props} />);
    return props;
};

describe('when rendering the systems', () => {
    it('names the system level as every machine caller', () => {
        renderSystems();
        expect(screen.getByText('Every machine caller')).toBeDefined();
    });

    it('withdraws from every machine caller with an empty client', () => {
        const props = renderSystems();
        fireEvent.click(screen.getByRole('button', { name: 'Withdraw Viewer from Every machine caller' }));
        expect(props.onWithdraw).toHaveBeenCalledWith('', 'Viewer');
    });

    it('assigns to the client typed', () => {
        const props = renderSystems();
        fireEvent.change(screen.getByLabelText('Client id'), { target: { value: ' ci ' } });
        fireEvent.change(screen.getByLabelText('Role'), { target: { value: 'Viewer' } });
        fireEvent.click(screen.getByRole('button', { name: 'Assign' }));
        expect(props.onAssign).toHaveBeenCalledWith('ci', 'Viewer');
    });
});
