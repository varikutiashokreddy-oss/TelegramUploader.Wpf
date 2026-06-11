// JavaScript source code
const { TelegramClient } = require('mtcute');
const fs = require('fs');
const path = require('path');

let client = null;

async function ensureClient(config) {
    if (client) return client;

    client = new TelegramClient({
        apiId: Number(config.apiId),
        apiHash: config.apiHash,
        storage: 'fs',
        storageOptions: {
            dir: path.join(__dirname, 'sessions')
        }
    });

    await client.start({
        phone: config.phoneNumber,
        code: async () => {
            throw new Error('Code input must be handled via a dedicated flow (not implemented here).');
        },
        password: async () => {
            throw new Error('Password input must be handled via a dedicated flow (not implemented here).');
        }
    });

    return client;
}

module.exports = {
    login: async function (config, cb) {
        try {
            const c = await ensureClient(config);
            const me = await c.getMe();
            cb(null, {
                id: me.id,
                username: me.username,
                firstName: me.firstName,
                lastName: me.lastName
            });
        } catch (err) {
            cb(err, null);
        }
    },

    listPeers: async function (config, cb) {
        try {
            const c = await ensureClient(config);
            const dialogs = await c.getDialogs({ limit: 100 });

            const peers = dialogs.map(d => ({
                id: d.id,
                title: d.title,
                type: d.type
            }));

            cb(null, peers);
        } catch (err) {
            cb(err, null);
        }
    },

    uploadFile: async function (args, cb) {
        const { config, filePath, peerId, caption } = args;

        try {
            const c = await ensureClient(config);

            const stat = fs.statSync(filePath);
            const stream = fs.createReadStream(filePath);

            await c.sendDocument({
                to: peerId,
                file: {
                    stream,
                    size: stat.size,
                    filename: path.basename(filePath)
                },
                caption: caption || ''
            });

            cb(null, { success: true });
        } catch (err) {
            cb(err, null);
        }
    }
};
