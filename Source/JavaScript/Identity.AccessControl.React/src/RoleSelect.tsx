// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Props for {@link RoleSelect}.
 */
export interface RoleSelectProps {
    /** The roles that can be chosen. */
    roles: readonly string[];

    /** The chosen role; empty when none is. */
    value: string;

    /** Called with the role chosen. */
    onChange: (role: string) => void;

    /** The label of the field. */
    label: string;

    /** The text shown before a role is chosen. */
    placeholder: string;
}

/**
 * Chooses one of the roles of a product.
 */
export const RoleSelect = ({ roles, value, onChange, label, placeholder }: RoleSelectProps) => (
    <label className='access-control-field'>
        <span>{label}</span>
        <select className='access-control-select' aria-label={label} value={value} onChange={event => onChange(event.target.value)}>
            <option value=''>{placeholder}</option>
            {roles.map(role => <option key={role} value={role}>{role}</option>)}
        </select>
    </label>
);
