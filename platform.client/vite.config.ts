import { fileURLToPath, URL } from 'node:url';

import { federation } from '@module-federation/vite';
import { defineConfig, type Plugin } from 'vite';
import plugin from '@vitejs/plugin-react';
import fs from 'fs';
import path from 'path';
import child_process from 'child_process';
import { env } from 'process';

const baseFolder =
    env.APPDATA !== undefined && env.APPDATA !== ''
        ? `${env.APPDATA}/ASP.NET/https`
        : `${env.HOME}/.aspnet/https`;

const certificateName = "platform.client";
const certFilePath = path.join(baseFolder, `${certificateName}.pem`);
const keyFilePath = path.join(baseFolder, `${certificateName}.key`);

if (!fs.existsSync(certFilePath) || !fs.existsSync(keyFilePath)) {
    if (0 !== child_process.spawnSync('dotnet', [
        'dev-certs',
        'https',
        '--export-path',
        certFilePath,
        '--format',
        'Pem',
        '--no-password',
    ], { stdio: 'inherit', }).status) {
        throw new Error("Could not create certificate.");
    }
}

const clientRoot = fileURLToPath(new URL('.', import.meta.url));

function shared(requiredVersion: string) {
    return { singleton: true, requiredVersion, eager: true };
}

// Runs before any React component module. The HTML preamble is missing when this
// page is not served by Vite's index transform, and the refresh check in each
// component then throws.
function devRefreshPreamble(): Plugin {
    const virtualId = '/@refresh-preamble';
    const resolvedId = '\0refresh-preamble';
    return {
        name: 'dev-refresh-preamble',
        resolveId(id) {
            if (id === virtualId) return resolvedId;
        },
        load(id) {
            if (id !== resolvedId) return;
            if (!this.meta.watchMode) return 'export {}';
            return [
                'import { injectIntoGlobalHook } from "/@react-refresh";',
                'injectIntoGlobalHook(window);',
                'window.$RefreshReg$ = () => {};',
                'window.$RefreshSig$ = () => (type) => type;',
                'export {};',
            ].join('\n');
        },
    };
}

// https://vitejs.dev/config/
export default defineConfig({
    plugins: [
        devRefreshPreamble(),
        ...federation({
            name: 'platform',
            dts: false,
            hostInitInjectLocation: 'entry',
            dev: { remoteHmr: true },
            remotes: {
                rupeewise: {
                    type: 'module',
                    name: 'rupeewise',
                    entry: 'https://localhost:7006/remotes/rupeewise/remoteEntry.js',
                },
            },
            shared: {
                react: shared('^19.3.1'),
                'react-dom': shared('^19.3.1'),
                'react/jsx-runtime': shared('^19.3.1'),
                'react/jsx-dev-runtime': shared('^19.3.1'),
                'react-router': shared('^7.18.8'),
                'react-router-dom': shared('^7.18.8'),
            },
        }),
        plugin(),
    ],
    resolve: {
        alias: {
            '@': fileURLToPath(new URL('./src', import.meta.url)),
        }
    },
    build: {
        target: 'chrome89',
        rollupOptions: {
            input: {
                main: path.join(clientRoot, 'index.html'),
                admin: path.join(clientRoot, 'admin.html'),
            }
        }
    },
    server: {
        port: 5173,
        strictPort: true,
        origin: "https://localhost:7006",
        hmr: {
            protocol: "wss",
            host: "localhost",
            clientPort: 7006,
        },
        https: {
            key: fs.readFileSync(keyFilePath),
            cert: fs.readFileSync(certFilePath),
        }
    }
})
