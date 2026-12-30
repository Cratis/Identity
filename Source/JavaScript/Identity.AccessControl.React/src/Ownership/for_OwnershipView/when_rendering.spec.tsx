// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { OwnershipView, OwnershipViewProps } from '../OwnershipView';

afterEach(cleanup);

const renderOwnership = (isDecided: boolean) => {
    const props: OwnershipViewProps = {
        ownership: { ownerTenant: 'kelda', mayEnterAnyTenant: true, isDecided },
        onSave: vi.fn()
    };
    render(<OwnershipView {...props} />);
    return props;
};

describe('when rendering the ownership', () => {
    it('shows the owner tenant', () => {
        renderOwnership(true);
        expect((screen.getByLabelText('Owner tenant') as HTMLInputElement).value).toBe('kelda');
    });

    it('says when the operator decided it', () => {
        renderOwnership(true);
        expect(screen.getByText('Decided here. It replaces what the product is configured with.')).toBeDefined();
    });

    it('says when the product is configured with it', () => {
        renderOwnership(false);
        expect(screen.getByText('Not decided here. The product is configured with this.')).toBeDefined();
    });

    it('decides what was typed and whether its people may enter every tenant', () => {
        const props = renderOwnership(true);
        fireEvent.change(screen.getByLabelText('Owner tenant'), { target: { value: ' acme ' } });
        fireEvent.click(screen.getByLabelText('The people of the owner tenant may enter every tenant'));
        fireEvent.click(screen.getByRole('button', { name: 'Save' }));
        expect(props.onSave).toHaveBeenCalledWith('acme', false);
    });
});
